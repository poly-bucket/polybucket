using System.Collections.Concurrent;
using System.Net.Http.Headers;
using System.Net.Http.Json;
using System.Security.Cryptography;
using System.Text;
using System.Text.Json;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using PolyBucket.Api.Features.Federation.GetCatalog.Http;
using PolyBucket.Api.Features.Federation.Services;
using PolyBucket.Api.Features.Federation.SyncFederatedInstance.Http;
using PolyBucket.Api.Features.Federation.SyncFederatedInstance.Repository;
using PolyBucket.Api.Features.SystemSettings.Services;
using PolyBucket.Database.Entities.Federation;

namespace PolyBucket.Api.Features.Federation.SyncFederatedInstance.Domain;

public interface IFederationCatalogSyncService
{
    Task<ActionResult<SyncFederatedInstanceResponse>> SyncInstanceAsync(
        Guid instanceId,
        Guid actorUserId,
        CancellationToken cancellationToken = default);
}

public class FederationCatalogSyncService(
    ISyncFederatedInstanceRepository repository,
    IFederationTokenService tokenService,
    IFederationImportService importService,
    ISiteModelAdvancedPolicy advancedPolicy,
    IHttpClientFactory httpClientFactory) : IFederationCatalogSyncService
{
    private const int DefaultPageSize = 50;
    private const int MaxPages = 1000;

    private static readonly ConcurrentDictionary<Guid, SemaphoreSlim> InstanceLocks = new();
    private static readonly JsonSerializerOptions JsonOptions = new()
    {
        PropertyNameCaseInsensitive = true
    };

    public async Task<ActionResult<SyncFederatedInstanceResponse>> SyncInstanceAsync(
        Guid instanceId,
        Guid actorUserId,
        CancellationToken cancellationToken = default)
    {
        var instanceLock = InstanceLocks.GetOrAdd(instanceId, _ => new SemaphoreSlim(1, 1));
        if (!await instanceLock.WaitAsync(0, cancellationToken))
        {
            return new ConflictObjectResult("A sync is already in progress for this federated instance");
        }

        try
        {
            var instance = await repository.Context.FederatedInstances
                .FirstOrDefaultAsync(i => i.Id == instanceId, cancellationToken);

            if (instance == null)
            {
                return new NotFoundObjectResult($"Federated instance with ID {instanceId} not found");
            }

            if (!instance.IsEnabled || instance.Status != FederationStatus.Active || string.IsNullOrWhiteSpace(instance.TheirToken))
            {
                return new UnprocessableEntityObjectResult("Federated instance must be enabled, Active, and hold a peer token before syncing");
            }

            string bearerToken;
            try
            {
                bearerToken = await tokenService.DecryptTokenAsync(instance.TheirToken);
            }
            catch
            {
                return new UnprocessableEntityObjectResult("Could not decrypt remote federation token");
            }

            var catalogModels = await FetchAllCatalogModelsAsync(instance.BaseUrl, bearerToken, cancellationToken);
            if (catalogModels == null)
            {
                return new UnprocessableEntityObjectResult("Failed to fetch catalog from remote instance");
            }

            var advanced = await advancedPolicy.GetSnapshotAsync(cancellationToken);
            var defaultIntervalMinutes = await repository.Context.FederationSettings
                .AsNoTracking()
                .Select(s => s.DefaultSyncIntervalMinutes)
                .FirstOrDefaultAsync(cancellationToken);

            var existingByRemoteId = await repository.Context.FederatedModels
                .Where(m => m.FederatedInstanceId == instance.Id
                    && m.Direction == FederationDirection.Incoming
                    && m.RemoteModelId != null)
                .ToDictionaryAsync(m => m.RemoteModelId!.Value, cancellationToken);

            var now = DateTime.UtcNow;
            var seenRemoteIds = new HashSet<Guid>();
            var discoveredCount = 0;
            var importedCount = 0;
            var updatedCount = 0;
            var deletedCount = 0;
            var failedCount = 0;

            foreach (var item in catalogModels)
            {
                if (!Guid.TryParse(item.Id, out var remoteModelGuid))
                {
                    continue;
                }

                seenRemoteIds.Add(remoteModelGuid);
                discoveredCount++;

                var metadataHash = ComputeMetadataHash(item);
                var isExisting = existingByRemoteId.TryGetValue(remoteModelGuid, out var staged);
                var previousHash = staged?.MetadataHash;

                if (!isExisting || staged == null)
                {
                    staged = new FederatedModel
                    {
                        Id = Guid.NewGuid(),
                        FederatedInstanceId = instance.Id,
                        RemoteModelId = remoteModelGuid,
                        Direction = FederationDirection.Incoming,
                        CreatedById = actorUserId,
                        CreatedAt = now
                    };
                    repository.Context.FederatedModels.Add(staged);
                    existingByRemoteId[remoteModelGuid] = staged;
                }

                ApplyCatalogMetadata(staged, item, metadataHash, now, actorUserId);
                await repository.Context.SaveChangesAsync(cancellationToken);

                if (staged.LocalModelId.HasValue && !string.Equals(previousHash, metadataHash, StringComparison.Ordinal))
                {
                    try
                    {
                        await importService.RefreshImportedModelAsync(instance, staged, item, actorUserId, cancellationToken);
                        updatedCount++;
                    }
                    catch (Exception ex)
                    {
                        staged.SyncStatus = ModelSyncStatus.Failed;
                        staged.SyncError = ex.Message;
                        failedCount++;
                        await repository.Context.SaveChangesAsync(cancellationToken);
                    }
                }
                else if (!staged.LocalModelId.HasValue && instance.AutoImportNewModels && advanced.EnableModelImport)
                {
                    try
                    {
                        await importService.ImportFromCatalogModelAsync(instance, staged, item, actorUserId, cancellationToken);
                        importedCount++;
                    }
                    catch (Exception ex)
                    {
                        staged.SyncStatus = ModelSyncStatus.Failed;
                        staged.SyncError = ex.Message;
                        failedCount++;
                        await repository.Context.SaveChangesAsync(cancellationToken);
                    }
                }
            }

            foreach (var existing in existingByRemoteId.Values)
            {
                if (!existing.RemoteModelId.HasValue ||
                    seenRemoteIds.Contains(existing.RemoteModelId.Value) ||
                    existing.SyncStatus == ModelSyncStatus.Deleted)
                {
                    continue;
                }

                existing.SyncStatus = ModelSyncStatus.Deleted;
                existing.IsVisible = false;
                existing.LastSyncAt = now;
                existing.UpdatedAt = now;
                existing.UpdatedById = actorUserId;

                if (existing.LocalModelId.HasValue)
                {
                    var localModel = await repository.Context.Models
                        .FirstOrDefaultAsync(m => m.Id == existing.LocalModelId.Value, cancellationToken);
                    if (localModel != null)
                    {
                        localModel.IsPublic = false;
                        localModel.LastFederationSync = now;
                        localModel.UpdatedAt = now;
                        localModel.UpdatedById = actorUserId;
                    }
                }

                deletedCount++;
            }

            instance.LastSyncAt = now;
            instance.UpdatedAt = now;
            instance.UpdatedById = actorUserId;
            instance.NextSyncAt = instance.SyncMode == SyncMode.Automatic
                ? FederationSyncScheduleCalculator.CalculateNextSyncAt(now, instance.SyncInterval, defaultIntervalMinutes)
                : null;

            await repository.Context.SaveChangesAsync(cancellationToken);

            return new OkObjectResult(new SyncFederatedInstanceResponse
            {
                InstanceId = instance.Id,
                DiscoveredCount = discoveredCount,
                ImportedCount = importedCount,
                UpdatedCount = updatedCount,
                DeletedCount = deletedCount,
                FailedCount = failedCount,
                LastSyncAt = now,
                NextSyncAt = instance.NextSyncAt
            });
        }
        finally
        {
            instanceLock.Release();
        }
    }

    private async Task<List<CatalogModelDto>?> FetchAllCatalogModelsAsync(
        string baseUrl,
        string bearerToken,
        CancellationToken cancellationToken)
    {
        var httpClient = httpClientFactory.CreateClient(FederationWellKnownClient.HttpClientName);
        httpClient.Timeout = TimeSpan.FromSeconds(30);
        var remoteBase = baseUrl.TrimEnd('/');
        var results = new List<CatalogModelDto>();

        for (var page = 1; page <= MaxPages; page++)
        {
            using var request = new HttpRequestMessage(
                HttpMethod.Get,
                $"{remoteBase}/federation/catalog?page={page}&pageSize={DefaultPageSize}");
            request.Headers.Authorization = new AuthenticationHeaderValue("Bearer", bearerToken);

            HttpResponseMessage response;
            try
            {
                response = await httpClient.SendAsync(request, cancellationToken);
            }
            catch
            {
                return null;
            }

            using (response)
            {
                if (!response.IsSuccessStatusCode)
                {
                    return null;
                }

                CatalogResponse? catalogPage;
                try
                {
                    catalogPage = await response.Content.ReadFromJsonAsync<CatalogResponse>(JsonOptions, cancellationToken);
                }
                catch (Exception ex) when (ex is JsonException or NotSupportedException)
                {
                    return null;
                }

                if (catalogPage == null)
                {
                    return null;
                }

                if (catalogPage.Models.Count == 0)
                {
                    break;
                }

                results.AddRange(catalogPage.Models);

                if (results.Count >= catalogPage.TotalModels || catalogPage.Models.Count < DefaultPageSize)
                {
                    break;
                }
            }
        }

        return results;
    }

    private static void ApplyCatalogMetadata(
        FederatedModel staged,
        CatalogModelDto item,
        string metadataHash,
        DateTime now,
        Guid actorUserId)
    {
        var formats = item.Files
            .Select(f => Path.GetExtension(f.Name).TrimStart('.').ToLowerInvariant())
            .Where(ext => !string.IsNullOrWhiteSpace(ext))
            .Distinct()
            .OrderBy(ext => ext, StringComparer.Ordinal)
            .ToList();

        staged.RemoteModelName = item.Name;
        staged.RemoteModelDescription = item.Description;
        staged.RemoteAuthorName = item.Author.Username;
        staged.RemoteCreatedAt = item.CreatedAt;
        staged.RemoteUpdatedAt = item.UpdatedAt;
        staged.RemoteThumbnailUrl = item.ThumbnailUrl;
        staged.RemoteDownloads = item.Downloads;
        staged.RemoteLikes = item.Likes;
        staged.RemoteCategories = JsonSerializer.Serialize(item.Categories);
        staged.RemoteTags = JsonSerializer.Serialize(item.Tags);
        staged.RemoteLicense = item.License;
        staged.RemoteIsNSFW = item.IsNSFW;
        staged.RemoteIsAIGenerated = item.IsAIGenerated;
        staged.RemoteFileSize = item.FilesSize;
        staged.RemoteFileFormats = JsonSerializer.Serialize(formats);
        staged.MetadataHash = metadataHash;
        staged.LastSyncAt = now;
        staged.SyncStatus = ModelSyncStatus.Synced;
        staged.SyncError = null;
        staged.IsVisible = true;
        staged.UpdatedAt = now;
        staged.UpdatedById = actorUserId;
    }

    public static string ComputeMetadataHash(CatalogModelDto item)
    {
        var payload = new
        {
            item.Id,
            item.Name,
            item.Description,
            item.License,
            item.IsNSFW,
            item.IsAIGenerated,
            UpdatedAt = item.UpdatedAt.ToUniversalTime().ToString("O"),
            Categories = item.Categories.OrderBy(c => c, StringComparer.Ordinal).ToList(),
            Tags = item.Tags.OrderBy(t => t, StringComparer.Ordinal).ToList(),
            Files = item.Files
                .OrderBy(f => f.Id, StringComparer.Ordinal)
                .Select(f => new { f.Id, f.Name, f.Size, f.MimeType, f.IsThumbnail })
                .ToList()
        };

        var bytes = Encoding.UTF8.GetBytes(JsonSerializer.Serialize(payload));
        return Convert.ToHexString(SHA256.HashData(bytes));
    }
}
