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
using PolyBucket.Api.Features.ModelModeration.Domain;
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
    IModelModerationEnqueueService moderationEnqueueService,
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

            var syncSince = instance.LastSyncAt;
            var usedIncrementalSync = false;
            HashSet<Guid> incrementalDeletedRemoteIds = new();
            List<CatalogModelDto>? catalogModels;
            if (syncSince.HasValue)
            {
                var incremental = await TryFetchIncrementalCatalogAsync(
                    instance.BaseUrl,
                    bearerToken,
                    syncSince.Value,
                    cancellationToken);
                if (incremental == null)
                {
                    catalogModels = await FetchAllCatalogModelsAsync(instance.BaseUrl, bearerToken, cancellationToken);
                }
                else
                {
                    usedIncrementalSync = true;
                    catalogModels = incremental.CatalogModels;
                    incrementalDeletedRemoteIds = incremental.DeletedRemoteIds;
                }
            }
            else
            {
                catalogModels = await FetchAllCatalogModelsAsync(instance.BaseUrl, bearerToken, cancellationToken);
            }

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
                else if (staged.LocalModelId.HasValue && string.Equals(previousHash, metadataHash, StringComparison.Ordinal))
                {
                    var localModel = await repository.Context.Models
                        .FirstOrDefaultAsync(m => m.Id == staged.LocalModelId.Value, cancellationToken);
                    if (localModel != null && !localModel.IsPublic)
                    {
                        await moderationEnqueueService.ApplyModerationStateForPublicVisibilityChangeAsync(
                            localModel,
                            localModel.AuthorId,
                            cancellationToken);
                        localModel.LastFederationSync = now;
                        localModel.UpdatedAt = now;
                        localModel.UpdatedById = actorUserId;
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

            if (usedIncrementalSync)
            {
                foreach (var deletedRemoteId in incrementalDeletedRemoteIds)
                {
                    if (!existingByRemoteId.TryGetValue(deletedRemoteId, out var existing) || !existing.RemoteModelId.HasValue)
                    {
                        continue;
                    }

                    deletedCount += await HideStagedModelAsync(existing, now, actorUserId, cancellationToken);
                }
            }
            else
            {
                foreach (var existing in existingByRemoteId.Values)
                {
                    if (!existing.RemoteModelId.HasValue ||
                        seenRemoteIds.Contains(existing.RemoteModelId.Value))
                    {
                        continue;
                    }

                    deletedCount += await HideStagedModelAsync(existing, now, actorUserId, cancellationToken);
                }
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

    private sealed record IncrementalCatalogFetchResult(
        List<CatalogModelDto> CatalogModels,
        HashSet<Guid> DeletedRemoteIds);

    private async Task<IncrementalCatalogFetchResult?> TryFetchIncrementalCatalogAsync(
        string baseUrl,
        string bearerToken,
        DateTime since,
        CancellationToken cancellationToken)
    {
        var httpClient = httpClientFactory.CreateClient(FederationWellKnownClient.HttpClientName);
        httpClient.Timeout = TimeSpan.FromSeconds(30);
        var remoteBase = baseUrl.TrimEnd('/');
        var sinceParameter = Uri.EscapeDataString(since.ToUniversalTime().ToString("O"));

        using var changesRequest = new HttpRequestMessage(
            HttpMethod.Get,
            $"{remoteBase}/federation/catalog/changes?since={sinceParameter}");
        changesRequest.Headers.Authorization = new AuthenticationHeaderValue("Bearer", bearerToken);

        HttpResponseMessage changesResponse;
        try
        {
            changesResponse = await httpClient.SendAsync(changesRequest, cancellationToken);
        }
        catch
        {
            return null;
        }

        using (changesResponse)
        {
            if (!changesResponse.IsSuccessStatusCode)
            {
                return null;
            }

            CatalogChangesResponse? changes;
            try
            {
                changes = await changesResponse.Content.ReadFromJsonAsync<CatalogChangesResponse>(JsonOptions, cancellationToken);
            }
            catch (Exception ex) when (ex is JsonException or NotSupportedException)
            {
                return null;
            }

            if (changes == null)
            {
                return null;
            }

            var deletedRemoteIds = changes.Models
                .Where(change => string.Equals(change.Action, "deleted", StringComparison.OrdinalIgnoreCase))
                .Select(change => Guid.TryParse(change.Id, out var parsed) ? parsed : Guid.Empty)
                .Where(id => id != Guid.Empty)
                .ToHashSet();

            var catalogModels = await FetchAllCatalogModelsAsync(
                baseUrl,
                bearerToken,
                cancellationToken,
                since);
            if (catalogModels == null)
            {
                return null;
            }

            return new IncrementalCatalogFetchResult(catalogModels, deletedRemoteIds);
        }
    }

    private async Task<List<CatalogModelDto>?> FetchAllCatalogModelsAsync(
        string baseUrl,
        string bearerToken,
        CancellationToken cancellationToken,
        DateTime? since = null)
    {
        var httpClient = httpClientFactory.CreateClient(FederationWellKnownClient.HttpClientName);
        httpClient.Timeout = TimeSpan.FromSeconds(30);
        var remoteBase = baseUrl.TrimEnd('/');
        var results = new List<CatalogModelDto>();
        var sinceParameter = since.HasValue
            ? $"&since={Uri.EscapeDataString(since.Value.ToUniversalTime().ToString("O"))}"
            : string.Empty;

        for (var page = 1; page <= MaxPages; page++)
        {
            using var request = new HttpRequestMessage(
                HttpMethod.Get,
                $"{remoteBase}/federation/catalog?page={page}&pageSize={DefaultPageSize}{sinceParameter}");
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

    private async Task<int> HideStagedModelAsync(
        FederatedModel existing,
        DateTime now,
        Guid actorUserId,
        CancellationToken cancellationToken)
    {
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

        return 1;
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
