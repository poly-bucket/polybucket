using System.IO.Pipelines;
using System.Security.Claims;
using Microsoft.AspNetCore.Http;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;
using PolyBucket.Api.Features.Files.Domain;
using PolyBucket.Api.Features.Models.Common;
using PolyBucket.Database.Entities.Models;
using PolyBucket.Api.Features.Models.DownloadModel.Repository;
using PolyBucket.Api.Features.Models.RecordModelDownload.Domain;
using PolyBucket.Storage;
using PolyBucket.Storage.Settings;

namespace PolyBucket.Api.Features.Models.DownloadModel.Domain;

public class DownloadModelService(
    IDownloadModelRepository repository,
    IModelFileAccessEvaluator accessEvaluator,
    IStorageService storageService,
    IOptions<StorageSettings> storageOptions,
    IHttpContextAccessor httpContextAccessor,
    IModelDownloadCounter downloadCounter,
    IModelDownloadZipBuildGate zipBuildGate,
    ModelDownloadZipWriter zipWriter,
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
                    var rawStream = await storageService.DownloadAsync(objectKey, cancellationToken);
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

            if (!await zipBuildGate.TryAcquireAsync(cancellationToken))
            {
                return DownloadModelOutcome.ServiceUnavailable();
            }

            var zipFileName = $"{bundle.Name.Replace(" ", "_")}_{DateTime.UtcNow:yyyyMMdd}.zip";
            var pipe = new Pipe();
            var writeTask = WriteZipToPipeAsync(pipe, bundle, zipBuildGate, cancellationToken);

            var (zipDownloads, zipCounted) = await RecordDownloadAsync(id, user, cancellationToken);
            var zipStream = new ModelDownloadZipPipeStream(pipe.Reader, writeTask);
            _logger.LogInformation("Returning streamed ZIP for model {ModelId}: {FileName}", bundle.Id, zipFileName);
            return DownloadModelOutcome.OkZipStream(zipStream, zipFileName, ownerDisposes: true, zipDownloads, zipCounted);
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Critical error occurred while downloading model {ModelId}: {ErrorMessage}", id, ex.Message);
            return DownloadModelOutcome.Error500("An error occurred while downloading the model");
        }
    }

    private async Task WriteZipToPipeAsync(
        Pipe pipe,
        DownloadModelBundle bundle,
        IModelDownloadZipBuildGate gate,
        CancellationToken cancellationToken)
    {
        try
        {
            await using var writerStream = pipe.Writer.AsStream(leaveOpen: false);
            await zipWriter.WriteAsync(
                writerStream,
                bundle,
                storageService,
                _storageSettings,
                _logger,
                cancellationToken);
            await pipe.Writer.CompleteAsync();
        }
        catch (Exception ex)
        {
            await pipe.Writer.CompleteAsync(ex);
        }
        finally
        {
            gate.Release();
        }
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