using System.IO.Compression;
using System.Text;
using Microsoft.Extensions.Logging;
using PolyBucket.Api.Common.Services;
using PolyBucket.Api.Features.Models.Common;
using PolyBucket.Storage;
using PolyBucket.Storage.Settings;

namespace PolyBucket.Api.Features.Models.DownloadModel.Domain;

public sealed class ModelDownloadZipWriter
{
    private const int ImageHeaderPeekSize = 32;

    public async Task WriteAsync(
        Stream destination,
        DownloadModelBundle bundle,
        IStorageService storageService,
        StorageSettings storageSettings,
        ILogger logger,
        CancellationToken cancellationToken)
    {
        var failedFiles = new List<string>();
        var zipFileName = $"{bundle.Name.Replace(" ", "_")}_{DateTime.UtcNow:yyyyMMdd}.zip";
        using var archive = new ZipArchive(destination, ZipArchiveMode.Create, leaveOpen: true);
        var totalFilesAdded = 0;

        foreach (var file in bundle.Files)
        {
            try
            {
                var objectKey = ExtractObjectKey(file.Path, storageSettings, logger);
                if (string.IsNullOrEmpty(objectKey))
                {
                    logger.LogWarning("Could not extract object key from path: {FilePath} for file: {FileName}", file.Path, file.Name);
                    failedFiles.Add(file.Name);
                    continue;
                }

                var added = await TryAddModelFileEntryAsync(
                    archive,
                    storageService,
                    objectKey,
                    $"files/{file.Name}",
                    file.Name,
                    bundle.Id,
                    logger,
                    cancellationToken);
                if (added)
                {
                    totalFilesAdded++;
                }
                else
                {
                    failedFiles.Add(file.Name);
                }
            }
            catch (Exception ex)
            {
                logger.LogError(ex, "Failed to download file {FileName} (ID: {FileId}) for model {ModelId}: {ErrorMessage}", file.Name, file.Id, bundle.Id, ex.Message);
                failedFiles.Add(file.Name);
            }
        }

        foreach (var preview in bundle.Previews)
        {
            try
            {
                var objectKey = ExtractObjectKey(preview.StorageKey, storageSettings, logger);
                if (string.IsNullOrEmpty(objectKey))
                {
                    logger.LogWarning("Could not extract object key from storage key: {StorageKey} for preview: {PreviewId}", preview.StorageKey, preview.Id);
                    failedFiles.Add($"preview_{preview.Size}");
                    continue;
                }

                await using var rawPreviewStream = await storageService.DownloadAsync(objectKey, cancellationToken);
                await using var previewContentStream = await OpenStoredContentForZipEntryAsync(rawPreviewStream, objectKey, cancellationToken);
                var entryBase = $"previews/preview_{preview.Size}_{preview.Width}x{preview.Height}";
                var added = await TryAddImageEntryAsync(
                    archive,
                    previewContentStream,
                    objectKey,
                    entryBase,
                    bundle.Id,
                    logger,
                    cancellationToken);
                if (added)
                {
                    totalFilesAdded++;
                    logger.LogDebug("Successfully added preview {PreviewSize} to archive for model {ModelId}", preview.Size, bundle.Id);
                }
                else
                {
                    failedFiles.Add($"preview_{preview.Size}");
                }
            }
            catch (Exception ex)
            {
                logger.LogError(ex, "Failed to download preview {PreviewId} for model {ModelId}: {ErrorMessage}", preview.Id, bundle.Id, ex.Message);
                failedFiles.Add($"preview_{preview.Size}");
            }
        }

        if (!string.IsNullOrEmpty(bundle.ThumbnailUrl) && bundle.Previews.Count == 0)
        {
            try
            {
                var objectKey = ExtractObjectKey(bundle.ThumbnailUrl, storageSettings, logger);
                if (!string.IsNullOrEmpty(objectKey))
                {
                    await using var rawThumbnailStream = await storageService.DownloadAsync(objectKey, cancellationToken);
                    await using var thumbnailContentStream = await OpenStoredContentForZipEntryAsync(rawThumbnailStream, objectKey, cancellationToken);
                    var added = await TryAddImageEntryAsync(
                        archive,
                        thumbnailContentStream,
                        objectKey,
                        "thumbnail",
                        bundle.Id,
                        logger,
                        cancellationToken);
                    if (added)
                    {
                        totalFilesAdded++;
                        logger.LogDebug("Successfully added thumbnail to archive for model {ModelId}", bundle.Id);
                    }
                    else
                    {
                        logger.LogWarning("Thumbnail stream is null or empty for model {ModelId}", bundle.Id);
                        failedFiles.Add("thumbnail");
                    }
                }
            }
            catch (Exception ex)
            {
                logger.LogError(ex, "Failed to download thumbnail for model {ModelId}: {ErrorMessage}", bundle.Id, ex.Message);
                failedFiles.Add("thumbnail");
            }
        }

        if (totalFilesAdded == 0)
        {
            var entry = archive.CreateEntry("README.txt", CompressionLevel.Optimal);
            await using var entryStream = entry.Open();
            await using var writer = new StreamWriter(entryStream, Encoding.UTF8, leaveOpen: true);
            await writer.WriteLineAsync($"Model: {bundle.Name}");
            await writer.WriteLineAsync($"Download Date: {DateTime.UtcNow:yyyy-MM-dd HH:mm:ss} UTC");
            await writer.WriteLineAsync("Note: No files were available for download.");
            await writer.FlushAsync(cancellationToken);
            totalFilesAdded++;
            logger.LogInformation("Created README.txt as no files were available for model {ModelId}", bundle.Id);
        }

        if (failedFiles.Count > 0)
        {
            await WriteFailedFilesManifestAsync(archive, failedFiles, cancellationToken);
            logger.LogWarning(
                "Download archive for model {ModelId} completed with {FailedCount} failed files: {FailedFiles}",
                bundle.Id,
                failedFiles.Count,
                string.Join(", ", failedFiles));
        }
        else
        {
            logger.LogInformation(
                "Successfully created download archive for model {ModelId} with {FileCount} files and {PreviewCount} previews",
                bundle.Id,
                bundle.Files.Count,
                bundle.Previews.Count);
        }

        logger.LogInformation("ZIP archive write completed for model {ModelId}: {ZipFileName}", bundle.Id, zipFileName);
    }

    private static async Task WriteFailedFilesManifestAsync(
        ZipArchive archive,
        IReadOnlyList<string> failedFiles,
        CancellationToken cancellationToken)
    {
        var entry = archive.CreateEntry("FAILED_FILES.txt", CompressionLevel.Optimal);
        await using var entryStream = entry.Open();
        await using var writer = new StreamWriter(entryStream, Encoding.UTF8, leaveOpen: true);
        await writer.WriteLineAsync("The following entries could not be included in this archive:");
        foreach (var name in failedFiles)
        {
            await writer.WriteLineAsync(name);
        }

        await writer.FlushAsync(cancellationToken);
    }

    private static async Task<Stream> OpenStoredContentForZipEntryAsync(
        Stream raw,
        string objectKey,
        CancellationToken cancellationToken)
    {
        if (!ModelStorageContentHelper.IsCompressedStoragePath(objectKey))
        {
            return raw;
        }

        var decompressed = new MemoryStream();
        await using (raw)
        await using (var gzip = new GZipStream(raw, CompressionMode.Decompress, leaveOpen: false))
        {
            await gzip.CopyToAsync(decompressed, cancellationToken);
        }

        decompressed.Position = 0;
        return decompressed;
    }

    private static async Task<bool> TryAddModelFileEntryAsync(
        ZipArchive archive,
        IStorageService storageService,
        string objectKey,
        string entryPath,
        string logName,
        Guid modelId,
        ILogger logger,
        CancellationToken cancellationToken)
    {
        await using var rawFileStream = await storageService.DownloadAsync(objectKey, cancellationToken);
        var entry = archive.CreateEntry(entryPath, CompressionLevel.Optimal);
        await using var entryStream = entry.Open();
        if (ModelStorageContentHelper.IsCompressedStoragePath(objectKey))
        {
            await using var gzip = new GZipStream(rawFileStream, CompressionMode.Decompress, leaveOpen: false);
            await gzip.CopyToAsync(entryStream, cancellationToken);
        }
        else
        {
            if (rawFileStream.CanSeek && rawFileStream.Length <= 0)
            {
                logger.LogWarning("File stream is empty for file: {FileName}", logName);
                return false;
            }

            await rawFileStream.CopyToAsync(entryStream, cancellationToken);
        }

        await entryStream.FlushAsync(cancellationToken);
        logger.LogDebug("Successfully added file {FileName} to archive for model {ModelId}", logName, modelId);
        return true;
    }

    private static async Task<bool> TryAddImageEntryAsync(
        ZipArchive archive,
        Stream content,
        string objectKey,
        string entryNameWithoutExtension,
        Guid modelId,
        ILogger logger,
        CancellationToken cancellationToken)
    {
        var peekBuffer = new byte[ImageHeaderPeekSize];
        var read = await content.ReadAsync(peekBuffer.AsMemory(0, peekBuffer.Length), cancellationToken);
        if (read <= 0)
        {
            return false;
        }

        var extension = FileSignatureValidator.ResolveArchiveExtension(objectKey, peekBuffer.AsSpan(0, read));
        var entry = archive.CreateEntry(entryNameWithoutExtension + extension, CompressionLevel.Optimal);
        await using var entryStream = entry.Open();
        await entryStream.WriteAsync(peekBuffer.AsMemory(0, read), cancellationToken);
        await content.CopyToAsync(entryStream, cancellationToken);
        await entryStream.FlushAsync(cancellationToken);

        logger.LogDebug(
            "Successfully added image entry {EntryName} to archive for model {ModelId}",
            entryNameWithoutExtension + extension,
            modelId);
        return true;
    }

    private static string? ExtractObjectKey(string filePath, StorageSettings storageSettings, ILogger logger)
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
            var bucketIndex = Array.IndexOf(pathSegments, storageSettings.BucketName);
            if (bucketIndex >= 0 && bucketIndex + 1 < pathSegments.Length)
            {
                return string.Join("/", pathSegments.Skip(bucketIndex + 1));
            }

            logger.LogWarning("Could not find bucket name '{BucketName}' in URL path: {FilePath}", storageSettings.BucketName, filePath);
            return null;
        }
        catch (Exception ex)
        {
            logger.LogError(ex, "Failed to parse URL for object key extraction: {FilePath}", filePath);
            return null;
        }
    }
}