using Microsoft.AspNetCore.Mvc;
using PolyBucket.Api.Features.Federation.GetCatalogModelFile.Repository;
using PolyBucket.Api.Features.Federation.Services;
using PolyBucket.Api.Features.Models.Common;
using PolyBucket.Storage;

namespace PolyBucket.Api.Features.Federation.GetCatalogModelFile.Domain;

public interface IGetCatalogModelFileService
{
    Task<IActionResult> GetFileAsync(
        Guid modelId,
        Guid fileId,
        string? authorizationHeader,
        CancellationToken cancellationToken = default);
}

public class GetCatalogModelFileService(
    IGetCatalogModelFileRepository repository,
    IFederationPeerTokenValidator peerTokenValidator,
    IStorageService storageService) : IGetCatalogModelFileService
{
    public async Task<IActionResult> GetFileAsync(
        Guid modelId,
        Guid fileId,
        string? authorizationHeader,
        CancellationToken cancellationToken = default)
    {
        var peer = await peerTokenValidator.ValidateAuthorizationHeaderAsync(authorizationHeader, cancellationToken);
        if (peer == null)
        {
            return new UnauthorizedObjectResult("Valid federation token required");
        }

        var file = await repository.GetPublicLocalModelFileAsync(modelId, fileId, cancellationToken);
        if (file == null)
        {
            return new NotFoundObjectResult("Model file not found");
        }

        var rawStream = await storageService.DownloadAsync(file.Path, cancellationToken);
        var stream = await ModelStorageContentHelper.OpenStoredContentAsync(rawStream, file.Path, cancellationToken);
        var contentType = string.IsNullOrWhiteSpace(file.MimeType) ? "application/octet-stream" : file.MimeType;

        return new FileStreamResult(stream, contentType)
        {
            FileDownloadName = file.Name
        };
    }
}
