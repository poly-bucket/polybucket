using System.Net.Http.Headers;
using System.Net.Http.Json;
using System.Security.Claims;
using System.Text.Json;
using Microsoft.AspNetCore.Http;
using Microsoft.EntityFrameworkCore;
using PolyBucket.Api.Features.Federation.GetCatalog.Http;
using PolyBucket.Api.Features.Federation.Repository;
using PolyBucket.Api.Features.Files.Domain;
using PolyBucket.Api.Features.ModelModeration.Domain;
using PolyBucket.Api.Features.Models.Common;
using PolyBucket.Api.Features.SystemSettings.Services;
using PolyBucket.Database.Entities.Federation;
using PolyBucket.Database.Entities.Models;
using PolyBucket.Database.Entities.Models.Enums;
using PolyBucket.Database.Persistence;
using PolyBucket.Storage;

namespace PolyBucket.Api.Features.Federation.Services;

public class FederationImportService(
    IFederationRepository federationRepository,
    PolyBucketDbContext context,
    IHttpContextAccessor httpContextAccessor,
    IHttpClientFactory httpClientFactory,
    IFederationTokenService tokenService,
    IStorageService storageService,
    ISiteModelFeaturePolicy featurePolicy,
    ISiteModelAdvancedPolicy advancedPolicy,
    ISiteUploadCompressionPolicy compressionPolicy,
    IModelModerationEnqueueService moderationEnqueueService) : IFederationImportService
{
    private const int CatalogPageSize = 50;
    private const int MaxCatalogPages = 1000;

    private static readonly JsonSerializerOptions JsonOptions = new()
    {
        PropertyNameCaseInsensitive = true
    };

    private static readonly string[] ImageExtensions = [".jpg", ".jpeg", ".png", ".gif", ".webp"];

    public async Task<Model> ImportModelAsync(
        string instanceId,
        string remoteModelId,
        Guid? actorUserId = null,
        CancellationToken cancellationToken = default)
    {
        await EnsureModelImportEnabledAsync(cancellationToken);

        if (!Guid.TryParse(instanceId, out var parsedInstanceId))
        {
            throw new InvalidOperationException($"Invalid federated instance ID: {instanceId}");
        }

        if (!Guid.TryParse(remoteModelId, out var parsedRemoteModelId))
        {
            throw new InvalidOperationException($"Invalid remote model ID: {remoteModelId}");
        }

        var instance = await federationRepository.GetFederatedInstanceAsync(parsedInstanceId);
        if (instance == null)
        {
            throw new InvalidOperationException($"Federated instance {instanceId} not found");
        }

        if (!instance.IsEnabled || instance.Status != FederationStatus.Active || string.IsNullOrWhiteSpace(instance.TheirToken))
        {
            throw new InvalidOperationException($"Federated instance {instance.Name} is not active or missing a peer token");
        }

        var resolvedActorId = ResolveActorUserId(actorUserId);

        var existingModel = await context.Models
            .FirstOrDefaultAsync(
                m => m.RemoteModelId == remoteModelId && m.RemoteInstanceId == instanceId,
                cancellationToken);

        if (existingModel != null)
        {
            throw new InvalidOperationException($"Model {remoteModelId} from instance {instanceId} has already been imported");
        }

        var bearerToken = await tokenService.DecryptTokenAsync(instance.TheirToken);
        var catalogModel = await FindRemoteCatalogModelAsync(instance.BaseUrl, bearerToken, remoteModelId, cancellationToken);
        if (catalogModel == null)
        {
            throw new InvalidOperationException($"Remote model {remoteModelId} was not found in peer catalog");
        }

        var staged = await context.FederatedModels.FirstOrDefaultAsync(
            m => m.FederatedInstanceId == instance.Id
                && m.Direction == FederationDirection.Incoming
                && m.RemoteModelId == parsedRemoteModelId,
            cancellationToken);

        if (staged == null)
        {
            var now = DateTime.UtcNow;
            staged = new FederatedModel
            {
                Id = Guid.NewGuid(),
                FederatedInstanceId = instance.Id,
                RemoteModelId = parsedRemoteModelId,
                Direction = FederationDirection.Incoming,
                RemoteModelName = catalogModel.Name,
                RemoteModelDescription = catalogModel.Description,
                RemoteAuthorName = catalogModel.Author.Username,
                RemoteCreatedAt = catalogModel.CreatedAt,
                RemoteUpdatedAt = catalogModel.UpdatedAt,
                RemoteThumbnailUrl = catalogModel.ThumbnailUrl,
                RemoteDownloads = catalogModel.Downloads,
                RemoteLikes = catalogModel.Likes,
                RemoteCategories = JsonSerializer.Serialize(catalogModel.Categories),
                RemoteTags = JsonSerializer.Serialize(catalogModel.Tags),
                RemoteLicense = catalogModel.License,
                RemoteIsNSFW = catalogModel.IsNSFW,
                RemoteIsAIGenerated = catalogModel.IsAIGenerated,
                RemoteFileSize = catalogModel.FilesSize,
                SyncStatus = ModelSyncStatus.Pending,
                CreatedById = resolvedActorId,
                CreatedAt = now
            };
            context.FederatedModels.Add(staged);
            await context.SaveChangesAsync(cancellationToken);
        }

        return await ImportFromCatalogModelAsync(instance, staged, catalogModel, resolvedActorId, cancellationToken);
    }

    public async Task<Model> ImportFromCatalogModelAsync(
        FederatedInstance instance,
        FederatedModel stagedModel,
        CatalogModelDto catalogModel,
        Guid actorUserId,
        CancellationToken cancellationToken = default)
    {
        await EnsureModelImportEnabledAsync(cancellationToken);

        if (string.IsNullOrWhiteSpace(instance.TheirToken))
        {
            throw new InvalidOperationException($"Federated instance {instance.Name} is missing a peer token");
        }

        var instanceIdString = instance.Id.ToString();
        var existingModel = await context.Models
            .FirstOrDefaultAsync(
                m => m.RemoteModelId == catalogModel.Id && m.RemoteInstanceId == instanceIdString,
                cancellationToken);

        if (existingModel != null)
        {
            stagedModel.LocalModelId = existingModel.Id;
            await context.SaveChangesAsync(cancellationToken);
            return existingModel;
        }

        var localAuthor = await GetOrCreateFederatedUserAsync(
            catalogModel.Author,
            instanceIdString,
            instance.BaseUrl,
            actorUserId,
            cancellationToken);

        var quotaOutcome = await featurePolicy.ValidateModelCreationQuotaAsync(
            localAuthor.Id,
            cancellationToken,
            includePerUserLimit: false);
        if (quotaOutcome.Kind != ModelCreationQuotaKind.Allowed)
        {
            throw new InvalidOperationException(quotaOutcome.Message ?? "Model import is not allowed.");
        }

        var bearerToken = await tokenService.DecryptTokenAsync(instance.TheirToken);
        var localModelId = Guid.NewGuid();
        var now = DateTime.UtcNow;
        var uploadedKeys = new List<string>();

        try
        {
            var (copiedFiles, thumbnailObjectKey, primaryFileUrl, totalStoredBytes) = await CopyRemoteFilesAsync(
                instance.BaseUrl,
                bearerToken,
                catalogModel,
                localModelId,
                actorUserId,
                now,
                uploadedKeys,
                cancellationToken);

            var localModel = new Model
            {
                Id = localModelId,
                Name = catalogModel.Name,
                Description = catalogModel.Description ?? string.Empty,
                ThumbnailUrl = thumbnailObjectKey,
                FileUrl = primaryFileUrl,
                Downloads = 0,
                Likes = 0,
                License = ParseLicense(catalogModel.License),
                Privacy = PrivacySettings.Public,
                AIGenerated = catalogModel.IsAIGenerated,
                WIP = false,
                NSFW = catalogModel.IsNSFW,
                IsRemix = false,
                RemixUrl = null,
                IsPublic = true,
                IsFeatured = false,
                AuthorId = localAuthor.Id,
                IsFederated = true,
                RemoteInstanceId = instanceIdString,
                RemoteModelId = catalogModel.Id,
                RemoteAuthorId = localAuthor.Id,
                LastFederationSync = now,
                CreatedById = actorUserId,
                CreatedAt = now,
                UpdatedById = actorUserId,
                UpdatedAt = now,
                Files = copiedFiles
            };

            await SyncModelMetadataFromCatalogAsync(localModel, catalogModel, cancellationToken);

            context.Models.Add(localModel);
            stagedModel.LocalModelId = localModel.Id;
            stagedModel.HasLocalCache = copiedFiles.Count > 0;
            stagedModel.CachedFileSize = totalStoredBytes;
            stagedModel.SyncStatus = ModelSyncStatus.Synced;
            stagedModel.SyncError = null;
            stagedModel.LastSyncAt = now;
            stagedModel.UpdatedAt = now;
            stagedModel.UpdatedById = actorUserId;

            await context.SaveChangesAsync(cancellationToken);
            await moderationEnqueueService.ApplyModerationStateForNewModelAsync(localModel, localAuthor.Id, cancellationToken);
            await context.SaveChangesAsync(cancellationToken);
            return localModel;
        }
        catch (Exception ex)
        {
            await RollbackUploadedKeysAsync(uploadedKeys);
            stagedModel.SyncStatus = ModelSyncStatus.Failed;
            stagedModel.SyncError = ex.Message;
            stagedModel.UpdatedAt = DateTime.UtcNow;
            stagedModel.UpdatedById = actorUserId;
            await context.SaveChangesAsync(CancellationToken.None);
            throw;
        }
    }

    public async Task<Model> RefreshImportedModelAsync(
        FederatedInstance instance,
        FederatedModel stagedModel,
        CatalogModelDto catalogModel,
        Guid actorUserId,
        CancellationToken cancellationToken = default)
    {
        await EnsureModelImportEnabledAsync(cancellationToken);

        if (!stagedModel.LocalModelId.HasValue)
        {
            return await ImportFromCatalogModelAsync(instance, stagedModel, catalogModel, actorUserId, cancellationToken);
        }

        var localModel = await context.Models
            .Include(m => m.Files)
            .FirstOrDefaultAsync(m => m.Id == stagedModel.LocalModelId.Value, cancellationToken);

        if (localModel == null)
        {
            stagedModel.LocalModelId = null;
            return await ImportFromCatalogModelAsync(instance, stagedModel, catalogModel, actorUserId, cancellationToken);
        }

        if (string.IsNullOrWhiteSpace(instance.TheirToken))
        {
            throw new InvalidOperationException($"Federated instance {instance.Name} is missing a peer token");
        }

        var bearerToken = await tokenService.DecryptTokenAsync(instance.TheirToken);
        var now = DateTime.UtcNow;
        var uploadedKeys = new List<string>();
        var previousPaths = localModel.Files.Select(f => f.Path).ToList();

        try
        {
            var (copiedFiles, thumbnailObjectKey, primaryFileUrl, totalStoredBytes) = await CopyRemoteFilesAsync(
                instance.BaseUrl,
                bearerToken,
                catalogModel,
                localModel.Id,
                actorUserId,
                now,
                uploadedKeys,
                cancellationToken);

            var existingFiles = localModel.Files.ToList();
            if (existingFiles.Count > 0)
            {
                context.ModelFiles.RemoveRange(existingFiles);
            }

            foreach (var file in copiedFiles)
            {
                context.ModelFiles.Add(file);
            }

            localModel.Name = catalogModel.Name;
            localModel.Description = catalogModel.Description ?? string.Empty;
            localModel.License = ParseLicense(catalogModel.License);
            localModel.AIGenerated = catalogModel.IsAIGenerated;
            localModel.NSFW = catalogModel.IsNSFW;
            localModel.ThumbnailUrl = thumbnailObjectKey;
            localModel.FileUrl = primaryFileUrl;
            localModel.IsPublic = true;
            localModel.LastFederationSync = now;
            localModel.UpdatedAt = now;
            localModel.UpdatedById = actorUserId;

            await SyncModelMetadataFromCatalogAsync(localModel, catalogModel, cancellationToken);

            stagedModel.HasLocalCache = copiedFiles.Count > 0;
            stagedModel.CachedFileSize = totalStoredBytes;
            stagedModel.SyncStatus = ModelSyncStatus.Synced;
            stagedModel.SyncError = null;
            stagedModel.LastSyncAt = now;
            stagedModel.UpdatedAt = now;
            stagedModel.UpdatedById = actorUserId;

            await context.SaveChangesAsync(cancellationToken);

            var activeKeySet = new HashSet<string>(uploadedKeys, StringComparer.Ordinal);
            foreach (var oldPath in previousPaths)
            {
                if (!activeKeySet.Contains(oldPath))
                {
                    try
                    {
                        await storageService.DeleteAsync(oldPath, CancellationToken.None);
                    }
                    catch
                    {
                    }
                }
            }

            return localModel;
        }
        catch (Exception ex)
        {
            var previousKeySet = new HashSet<string>(previousPaths, StringComparer.Ordinal);
            var keysToRollback = uploadedKeys.Where(k => !previousKeySet.Contains(k)).ToList();
            await RollbackUploadedKeysAsync(keysToRollback);
            stagedModel.SyncStatus = ModelSyncStatus.Failed;
            stagedModel.SyncError = ex.Message;
            stagedModel.UpdatedAt = DateTime.UtcNow;
            stagedModel.UpdatedById = actorUserId;
            await context.SaveChangesAsync(CancellationToken.None);
            throw;
        }
    }

    private async Task EnsureModelImportEnabledAsync(CancellationToken cancellationToken)
    {
        var advanced = await advancedPolicy.GetSnapshotAsync(cancellationToken);
        if (!advanced.EnableModelImport)
        {
            throw new UnauthorizedAccessException("Model import is disabled on this site.");
        }
    }

    private Guid ResolveActorUserId(Guid? actorUserId)
    {
        if (actorUserId.HasValue)
        {
            return actorUserId.Value;
        }

        var userIdClaim = httpContextAccessor.HttpContext?.User.FindFirstValue(ClaimTypes.NameIdentifier);
        if (string.IsNullOrEmpty(userIdClaim) || !Guid.TryParse(userIdClaim, out var parsed))
        {
            throw new UnauthorizedAccessException("User is not authenticated");
        }

        return parsed;
    }

    private async Task<CatalogModelDto?> FindRemoteCatalogModelAsync(
        string baseUrl,
        string bearerToken,
        string remoteModelId,
        CancellationToken cancellationToken)
    {
        var httpClient = httpClientFactory.CreateClient(FederationWellKnownClient.HttpClientName);
        httpClient.Timeout = TimeSpan.FromSeconds(30);
        var remoteBase = baseUrl.TrimEnd('/');
        var fetched = 0;

        for (var page = 1; page <= MaxCatalogPages; page++)
        {
            using var request = new HttpRequestMessage(
                HttpMethod.Get,
                $"{remoteBase}/federation/catalog?page={page}&pageSize={CatalogPageSize}");
            request.Headers.Authorization = new AuthenticationHeaderValue("Bearer", bearerToken);

            using var response = await httpClient.SendAsync(request, cancellationToken);
            if (!response.IsSuccessStatusCode)
            {
                throw new InvalidOperationException($"Failed to fetch peer catalog: HTTP {(int)response.StatusCode}");
            }

            var catalog = await response.Content.ReadFromJsonAsync<CatalogResponse>(JsonOptions, cancellationToken);
            if (catalog == null || catalog.Models.Count == 0)
            {
                return null;
            }

            var match = catalog.Models.FirstOrDefault(m => string.Equals(m.Id, remoteModelId, StringComparison.OrdinalIgnoreCase));
            if (match != null)
            {
                return match;
            }

            fetched += catalog.Models.Count;
            if (fetched >= catalog.TotalModels || catalog.Models.Count < CatalogPageSize)
            {
                return null;
            }
        }

        return null;
    }

    private async Task<(List<ModelFile> Files, string? ThumbnailObjectKey, string? PrimaryFileUrl, long TotalBytes)> CopyRemoteFilesAsync(
        string baseUrl,
        string bearerToken,
        CatalogModelDto catalogModel,
        Guid localModelId,
        Guid actorUserId,
        DateTime now,
        List<string> uploadedKeys,
        CancellationToken cancellationToken)
    {
        var httpClient = httpClientFactory.CreateClient(FederationWellKnownClient.HttpClientName);
        httpClient.Timeout = TimeSpan.FromMinutes(5);
        var remoteBase = baseUrl.TrimEnd('/');

        var copiedFiles = new List<ModelFile>();
        string? thumbnailObjectKey = null;
        string? primaryFileUrl = null;
        long totalStoredBytes = 0;

        foreach (var remoteFile in catalogModel.Files)
        {
            var leafFileName = ModelFileNameHelper.GetLeafFileName(remoteFile.Name);
            if (string.IsNullOrWhiteSpace(leafFileName))
            {
                continue;
            }

            var fileUrl = $"{remoteBase}/federation/catalog/models/{catalogModel.Id}/files/{remoteFile.Id}";
            using var request = new HttpRequestMessage(HttpMethod.Get, fileUrl);
            request.Headers.Authorization = new AuthenticationHeaderValue("Bearer", bearerToken);

            using var response = await httpClient.SendAsync(request, HttpCompletionOption.ResponseHeadersRead, cancellationToken);
            if (!response.IsSuccessStatusCode)
            {
                throw new InvalidOperationException($"Failed to download remote file {remoteFile.Name}: HTTP {(int)response.StatusCode}");
            }

            var contentType = !string.IsNullOrWhiteSpace(remoteFile.MimeType)
                ? remoteFile.MimeType
                : response.Content.Headers.ContentType?.MediaType ?? "application/octet-stream";

            var objectKey = $"models/{localModelId}/{leafFileName}";
            string storedPath;
            long storedSize;

            await using var remoteStream = await response.Content.ReadAsStreamAsync(cancellationToken);
            if (await compressionPolicy.ShouldCompressAsync(leafFileName, cancellationToken))
            {
                (storedPath, storedSize) = await ModelStorageContentHelper.CompressAndUploadAsync(
                    storageService,
                    objectKey,
                    remoteStream,
                    contentType,
                    cancellationToken);
            }
            else
            {
                storedSize = response.Content.Headers.ContentLength ?? remoteFile.Size;
                await storageService.UploadAsync(objectKey, remoteStream, contentType, cancellationToken);
                storedPath = objectKey;
            }

            uploadedKeys.Add(storedPath);
            totalStoredBytes += storedSize;

            var modelFile = new ModelFile
            {
                Id = Guid.NewGuid(),
                ModelId = localModelId,
                Name = leafFileName,
                Path = storedPath,
                Size = storedSize,
                MimeType = contentType,
                CreatedAt = now,
                CreatedById = actorUserId,
                UpdatedAt = now,
                UpdatedById = actorUserId
            };

            copiedFiles.Add(modelFile);

            if (remoteFile.IsThumbnail && thumbnailObjectKey == null)
            {
                thumbnailObjectKey = storedPath;
            }
            else if (primaryFileUrl == null && !remoteFile.IsThumbnail)
            {
                primaryFileUrl = storedPath;
            }
        }

        if (thumbnailObjectKey == null)
        {
            var firstImage = copiedFiles.FirstOrDefault(f => IsImageFile(f.Name));
            if (firstImage != null)
            {
                thumbnailObjectKey = firstImage.Path;
            }
        }

        primaryFileUrl ??= copiedFiles.FirstOrDefault()?.Path;

        return (copiedFiles, thumbnailObjectKey, primaryFileUrl, totalStoredBytes);
    }

    private async Task RollbackUploadedKeysAsync(IEnumerable<string> keys)
    {
        foreach (var key in keys)
        {
            try
            {
                await storageService.DeleteAsync(key, CancellationToken.None);
            }
            catch
            {
            }
        }
    }

    private async Task<User> GetOrCreateFederatedUserAsync(
        CatalogAuthorDto remoteAuthor,
        string instanceId,
        string instanceBaseUrl,
        Guid actorUserId,
        CancellationToken cancellationToken)
    {
        var remoteAuthorId = string.IsNullOrWhiteSpace(remoteAuthor.Id) ? remoteAuthor.Username : remoteAuthor.Id;
        var existing = await context.Users
            .FirstOrDefaultAsync(
                u => u.RemoteUserId == remoteAuthorId && u.RemoteInstanceId == instanceId,
                cancellationToken);

        if (existing != null)
        {
            return existing;
        }

        var instanceDomain = new Uri(instanceBaseUrl).Host;
        var username = string.IsNullOrWhiteSpace(remoteAuthor.Username) ? "federated" : remoteAuthor.Username;
        var now = DateTime.UtcNow;

        var federatedUser = new User
        {
            Id = Guid.NewGuid(),
            Username = $"{username}@{instanceDomain}",
            Email = $"federated-{remoteAuthorId}@{instanceDomain}",
            Salt = string.Empty,
            PasswordHash = string.Empty,
            ProfilePictureUrl = remoteAuthor.AvatarUrl,
            IsFederated = true,
            CanLogin = false,
            RemoteInstanceId = instanceId,
            RemoteUserId = remoteAuthorId,
            LastFederationSync = now,
            CreatedById = actorUserId,
            CreatedAt = now,
            UpdatedById = actorUserId,
            UpdatedAt = now
        };

        context.Users.Add(federatedUser);
        await context.SaveChangesAsync(cancellationToken);

        return federatedUser;
    }

    private async Task SyncModelMetadataFromCatalogAsync(
        Model model,
        CatalogModelDto catalogModel,
        CancellationToken cancellationToken)
    {
        model.Categories.Clear();
        foreach (var categoryName in catalogModel.Categories.Where(c => !string.IsNullOrWhiteSpace(c)))
        {
            var trimmed = categoryName.Trim();
            var existingCategory = await context.Categories
                .FirstOrDefaultAsync(c => c.Name == trimmed, cancellationToken);
            if (existingCategory == null)
            {
                existingCategory = new Category { Name = trimmed };
                context.Categories.Add(existingCategory);
            }

            model.Categories.Add(existingCategory);
        }

        model.Tags.Clear();
        foreach (var tagName in catalogModel.Tags.Where(t => !string.IsNullOrWhiteSpace(t)))
        {
            var trimmed = tagName.Trim();
            var existingTag = await context.Tags
                .FirstOrDefaultAsync(t => t.Name == trimmed, cancellationToken);
            if (existingTag == null)
            {
                existingTag = new Tag { Name = trimmed };
                context.Tags.Add(existingTag);
            }

            model.Tags.Add(existingTag);
        }
    }

    private static bool IsImageFile(string fileName)
    {
        var ext = Path.GetExtension(fileName);
        return ImageExtensions.Any(e => string.Equals(e, ext, StringComparison.OrdinalIgnoreCase));
    }

    private static LicenseTypes? ParseLicense(string? license)
    {
        if (string.IsNullOrWhiteSpace(license))
        {
            return null;
        }

        if (Enum.TryParse<LicenseTypes>(license, true, out var parsed))
        {
            return parsed;
        }

        return license.ToLowerInvariant() switch
        {
            "ccby4" or "cc_by" or "ccby" => LicenseTypes.CCBy4,
            "ccbysa4" or "cc_by_sa" or "ccbysa" => LicenseTypes.CCBySA4,
            "ccbync4" or "cc_by_nc" or "ccbync" => LicenseTypes.CCByNC4,
            "ccbyncsa4" or "cc_by_nc_sa" or "ccbyncsa" => LicenseTypes.CCByNCSA4,
            "ccbynd4" or "cc_by_nd" or "ccbynd" => LicenseTypes.CCByND4,
            "ccbyncnd4" or "cc_by_nc_nd" or "ccbyncnd" => LicenseTypes.CCByNCND4,
            "mit" => LicenseTypes.MIT,
            "gplv3" or "gpl" => LicenseTypes.GPLv3,
            "apache2" or "apache" => LicenseTypes.Apache2,
            "bsd" => LicenseTypes.BSD,
            _ => null
        };
    }
}
