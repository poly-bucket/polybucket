using System.IO.Compression;
using System.Linq;
using System.Security.Claims;
using Microsoft.AspNetCore.Http;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;
using PolyBucket.Api.Common.Services;
using PolyBucket.Api.Features.Files.Domain;
using PolyBucket.Api.Features.Models.Common;
using PolyBucket.Database.Entities.Models;
using PolyBucket.Api.Features.Models.DownloadModel.Repository;
using PolyBucket.Api.Features.Models.RecordModelDownload.Domain;
using PolyBucket.Database.Entities.Models.Enums;

namespace PolyBucket.Api.Features.Models.DownloadModel.Domain;

public class DownloadModelService(
    IDownloadModelRepository repository,
    IModelFileAccessEvaluator accessEvaluator,
    IStorageService storageService,
    IOptions<StorageSettings> storageOptions,
    IHttpContextAccessor httpContextAccessor,
    IModelDownloadCounter downloadCounter,
    ILogger<DownloadModelService> logger) : IDownloadModelService
{
    private readonly StorageSettings _storageSettings = storageOptions.Value;
    private readonly ILogger<DownloadModelService> _logger = logger;

    public async Task<DownloadModelOutcome> DownloadAsync(
        Guid id,
        ClaimsPrincipal user,
        CancellationToken cancellationToken = default)
    {
        try
        {
            var bundle = await repository.GetBundleForDownloadAsync(id, cancellationToken);
            if (bundle == null)
            {
                return DownloadModelOutcome.NotFound();
            }

            var modelForAccess = new Model
            {
                Id = bundle.Id,
                Privacy = bundle.Privacy,
                AuthorId = bundle.AuthorId
            };
            var access = await accessEvaluator.CanDownloadModelAsync(modelForAccess, user, cancellationToken);
            var denied = MapDownloadAccess(access);
            if (denied != null)
            {
                return denied;
            }

            var needsZip = bundle.Files.Count > 1 || bundle.Previews.Count > 0;
            if (!needsZip && bundle.Files.Count == 1)
            {
                var file = bundle.Files[0];
                var objectKey = ExtractObjectKey(file.Path);
                if (string.IsNullOrEmpty(objectKey))
                {
                    _logger.LogError("Could not extract object key from path: {FilePath} for single file download: {FileName}", file.Path, file.Name);
                    return DownloadModelOutcome.Error500("Invalid file path format");
                }

                try
                {
                    var rawStream = await storageService.DownloadAsync(objectKey);
                    var fileStream = await ModelStorageContentHelper.OpenStoredContentAsync(rawStream, objectKey, cancellationToken);
                    _logger.LogInformation("Successfully downloaded single file {FileName} for model {ModelId}", file.Name, bundle.Id);
                    var (downloads, counted) = await RecordDownloadAsync(id, user, cancellationToken);
                    return DownloadModelOutcome.OkSingle(
                        fileStream,
                        file.MimeType,
                        file.Name,
                        ownerDisposes: true,
                        downloads,
                        counted);
                }
                catch (Exception ex)
                {
                    _logger.LogError(ex, "Failed to download single file {FileName} for model {ModelId}: {ErrorMessage}", file.Name, bundle.Id, ex.Message);
                    return DownloadModelOutcome.Error500("Failed to download the file");
                }
            }

            var zipFileName = $"{bundle.Name.Replace(" ", "_")}_{DateTime.UtcNow:yyyyMMdd}.zip";
            var failedFiles = new List<string>();
            using var memoryStream = new MemoryStream();
            using (var archive = new ZipArchive(memoryStream, ZipArchiveMode.Create, true))
            {
                var totalFilesAdded = 0;
                foreach (var file in bundle.Files)
                {
                    try
                    {
                        var objectKey = ExtractObjectKey(file.Path);
                        if (string.IsNullOrEmpty(objectKey))
                        {
                            _logger.LogWarning("Could not extract object key from path: {FilePath} for file: {FileName}", file.Path, file.Name);
                            failedFiles.Add(file.Name);
                            continue;
                        }

                        await using var rawFileStream = await storageService.DownloadAsync(objectKey);
                        await using var fileStream = await ModelStorageContentHelper.OpenStoredContentAsync(rawFileStream, objectKey, cancellationToken);
                        if (fileStream is not { Length: > 0 })
                        {
                            _logger.LogWarning("File stream is null or empty for file: {FileName}", file.Name);
                            failedFiles.Add(file.Name);
                            continue;
                        }

                        var entry = archive.CreateEntry($"files/{file.Name}", CompressionLevel.Optimal);
                        await using var entryStream = entry.Open();
                        await fileStream.CopyToAsync(entryStream, cancellationToken);
                        await entryStream.FlushAsync(cancellationToken);
                        totalFilesAdded++;
                        _logger.LogDebug("Successfully added file {FileName} ({FileSize} bytes) to archive for model {ModelId}", file.Name, fileStream.Length, bundle.Id);
                    }
                    catch (Exception ex)
                    {
                        _logger.LogError(ex, "Failed to download file {FileName} (ID: {FileId}) for model {ModelId}: {ErrorMessage}", file.Name, file.Id, bundle.Id, ex.Message);
                        failedFiles.Add(file.Name);
                    }
                }

                foreach (var preview in bundle.Previews)
                {
                    try
                    {
                        var objectKey = ExtractObjectKey(preview.StorageKey);
                        if (string.IsNullOrEmpty(objectKey))
                        {
                            _logger.LogWarning("Could not extract object key from storage key: {StorageKey} for preview: {PreviewId}", preview.StorageKey, preview.Id);
                            failedFiles.Add($"preview_{preview.Size}");
                            continue;
                        }

                        await using var rawPreviewStream = await storageService.DownloadAsync(objectKey);
                        await using var previewStream = await ModelStorageContentHelper.OpenStoredContentAsync(rawPreviewStream, objectKey, cancellationToken);
                        if (previewStream is not { Length: > 0 })
                        {
                            _logger.LogWarning("Preview stream is null or empty for preview: {PreviewId}", preview.Id);
                            failedFiles.Add($"preview_{preview.Size}");
                            continue;
                        }

                        var entryBase = $"previews/preview_{preview.Size}_{preview.Width}x{preview.Height}";
                        await WriteImageEntryAsync(archive, previewStream, objectKey, entryBase, cancellationToken);
                        totalFilesAdded++;
                        _logger.LogDebug("Successfully added preview {PreviewSize} ({FileSize} bytes) to archive for model {ModelId}", preview.Size, previewStream.Length, bundle.Id);
                    }
                    catch (Exception ex)
                    {
                        _logger.LogError(ex, "Failed to download preview {PreviewId} for model {ModelId}: {ErrorMessage}", preview.Id, bundle.Id, ex.Message);
                        failedFiles.Add($"preview_{preview.Size}");
                    }
                }

                if (!string.IsNullOrEmpty(bundle.ThumbnailUrl) && bundle.Previews.Count == 0)
                {
                    try
                    {
                        var objectKey = ExtractObjectKey(bundle.ThumbnailUrl);
                        if (!string.IsNullOrEmpty(objectKey))
                        {
                            await using var rawThumbnailStream = await storageService.DownloadAsync(objectKey);
                            await using var thumbnailStream = await ModelStorageContentHelper.OpenStoredContentAsync(rawThumbnailStream, objectKey, cancellationToken);
                            if (thumbnailStream is { Length: > 0 })
                            {
                                await WriteImageEntryAsync(archive, thumbnailStream, objectKey, "thumbnail", cancellationToken);
                                totalFilesAdded++;
                                _logger.LogDebug("Successfully added thumbnail ({FileSize} bytes) to archive for model {ModelId}", thumbnailStream.Length, bundle.Id);
                            }
                            else
                            {
                                _logger.LogWarning("Thumbnail stream is null or empty for model {ModelId}", bundle.Id);
                                failedFiles.Add("thumbnail");
                            }
                        }
                    }
                    catch (Exception ex)
                    {
                        _logger.LogError(ex, "Failed to download thumbnail for model {ModelId}: {ErrorMessage}", bundle.Id, ex.Message);
                        failedFiles.Add("thumbnail");
                    }
                }

                if (totalFilesAdded == 0)
                {
                    var entry = archive.CreateEntry("README.txt", CompressionLevel.Optimal);
                    await using var entryStream = entry.Open();
                    using var writer = new StreamWriter(entryStream);
                    await writer.WriteLineAsync($"Model: {bundle.Name}");
                    await writer.WriteLineAsync($"Download Date: {DateTime.UtcNow:yyyy-MM-dd HH:mm:ss} UTC");
                    await writer.WriteLineAsync("Note: No files were available for download.");
                    await writer.FlushAsync(cancellationToken);
                    await entryStream.FlushAsync(cancellationToken);
                    totalFilesAdded++;
                    _logger.LogInformation("Created README.txt as no files were available for model {ModelId}", bundle.Id);
                }

                _logger.LogInformation("ZIP archive creation completed for model {ModelId}: {TotalFiles} files added, {FailedFiles} failures", bundle.Id, totalFilesAdded, failedFiles.Count);
            }

            memoryStream.Position = 0;
            if (memoryStream.Length == 0)
            {
                _logger.LogError("ZIP archive is empty after creation for model {ModelId}", bundle.Id);
                return DownloadModelOutcome.Error500("Failed to create download archive - archive is empty");
            }

            if (failedFiles.Count > 0)
            {
                _logger.LogWarning("Download completed for model {ModelId} with {FailedCount} failed files: {FailedFiles}", bundle.Id, failedFiles.Count, string.Join(", ", failedFiles));
            }
            else
            {
                _logger.LogInformation("Successfully created download archive for model {ModelId} with {FileCount} files and {PreviewCount} previews", bundle.Id, bundle.Files.Count, bundle.Previews.Count);
            }

            _logger.LogInformation("Returning ZIP file for model {ModelId}: {FileName} ({FileSize} bytes)", bundle.Id, zipFileName, memoryStream.Length);
            var zipBytes = memoryStream.ToArray();
            if (zipBytes.Length < 4
                || zipBytes[0] != 0x50
                || zipBytes[1] != 0x4B
                || zipBytes[2] != 0x03
                || zipBytes[3] != 0x04)
            {
                _logger.LogError("ZIP file validation failed for model {ModelId}: Invalid ZIP header", bundle.Id);
                return DownloadModelOutcome.Error500("Failed to create valid ZIP archive");
            }

            _logger.LogInformation("ZIP file validation passed for model {ModelId}: Header bytes: {HeaderBytes}", bundle.Id, BitConverter.ToString(zipBytes.AsSpan(0, 4).ToArray()));
            try
            {
                using var validationStream = new MemoryStream(zipBytes);
                using var validationArchive = new ZipArchive(validationStream, ZipArchiveMode.Read);
                var entryCount = validationArchive.Entries.Count;
                _logger.LogInformation("ZIP file structure validation passed for model {ModelId}: {EntryCount} entries found", bundle.Id, entryCount);
                foreach (var entry in validationArchive.Entries)
                {
                    _logger.LogDebug("ZIP entry: {EntryName}, Size: {EntrySize}, Compressed: {CompressedSize}", entry.Name, entry.Length, entry.CompressedLength);
                }
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "ZIP file structure validation failed for model {ModelId}: {ErrorMessage}", bundle.Id, ex.Message);
                return DownloadModelOutcome.Error500("Failed to create valid ZIP archive structure");
            }

            var (zipDownloads, zipCounted) = await RecordDownloadAsync(id, user, cancellationToken);
            return DownloadModelOutcome.OkZipFile(zipBytes, zipFileName, zipDownloads, zipCounted);
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Critical error occurred while downloading model {ModelId}: {ErrorMessage}", id, ex.Message);
            return DownloadModelOutcome.Error500("An error occurred while downloading the model");
        }
    }

    private static async Task WriteImageEntryAsync(
        ZipArchive archive,
        Stream content,
        string objectKey,
        string entryNameWithoutExtension,
        CancellationToken cancellationToken)
    {
        using var buffer = new MemoryStream();
        await content.CopyToAsync(buffer, cancellationToken);
        var bytes = buffer.ToArray();
        var extension = FileSignatureValidator.ResolveArchiveExtension(objectKey, bytes);
        var entry = archive.CreateEntry(entryNameWithoutExtension + extension, CompressionLevel.Optimal);
        await using var entryStream = entry.Open();
        await entryStream.WriteAsync(bytes, cancellationToken);
        await entryStream.FlushAsync(cancellationToken);
    }

    private async Task<(int Downloads, bool Counted)> RecordDownloadAsync(
        Guid modelId,
        ClaimsPrincipal user,
        CancellationToken cancellationToken)
    {
        var httpContext = httpContextAccessor.HttpContext;
        if (httpContext == null)
        {
            return (0, false);
        }

        var viewerKey = ModelEngagementViewerKey.Build(httpContext, user);
        return await downloadCounter.TryRecordDownloadAsync(modelId, viewerKey, cancellationToken);
    }

    private static DownloadModelOutcome? MapDownloadAccess(ModelDownloadAccessResult access) =>
        access switch
        {
            ModelDownloadAccessResult.Allowed => null,
            ModelDownloadAccessResult.Disabled => DownloadModelOutcome.Disabled(),
            ModelDownloadAccessResult.SignInRequired => DownloadModelOutcome.Unauthorized(),
            _ => DownloadModelOutcome.Forbid()
        };

    private string? ExtractObjectKey(string filePath)
    {
        if (string.IsNullOrEmpty(filePath))
        {
            return null;
        }

        if (!filePath.StartsWith("http", StringComparison.Ordinal))
        {
            return filePath;
        }

        try
        {
            var uri = new Uri(filePath);
            var pathSegments = uri.AbsolutePath.Split('/');
            var bucketIndex = Array.IndexOf(pathSegments, _storageSettings.BucketName);
            if (bucketIndex >= 0 && bucketIndex + 1 < pathSegments.Length)
            {
                return string.Join("/", pathSegments.Skip(bucketIndex + 1));
            }

            _logger.LogWarning("Could not find bucket name '{BucketName}' in URL path: {FilePath}", _storageSettings.BucketName, filePath);
            return null;
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Failed to parse URL for object key extraction: {FilePath}", filePath);
            return null;
        }
    }
}
