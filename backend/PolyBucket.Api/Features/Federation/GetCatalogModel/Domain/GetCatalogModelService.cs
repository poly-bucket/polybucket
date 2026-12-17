using Microsoft.AspNetCore.Mvc;
using PolyBucket.Api.Features.Federation.GetCatalog.Http;
using PolyBucket.Api.Features.Federation.GetCatalogModel.Repository;
using PolyBucket.Api.Features.Federation.Services;

namespace PolyBucket.Api.Features.Federation.GetCatalogModel.Domain;

public interface IGetCatalogModelService
{
    Task<ActionResult<CatalogModelDto>> GetModelAsync(Guid modelId, string? authorizationHeader, CancellationToken cancellationToken = default);
}

public class GetCatalogModelService(
    IGetCatalogModelRepository repository,
    IFederationPeerTokenValidator peerTokenValidator) : IGetCatalogModelService
{
    public async Task<ActionResult<CatalogModelDto>> GetModelAsync(Guid modelId, string? authorizationHeader, CancellationToken cancellationToken = default)
    {
        var peer = await peerTokenValidator.ValidateAuthorizationHeaderAsync(authorizationHeader, cancellationToken);
        if (peer == null)
            return new UnauthorizedObjectResult("Valid federation token required");

        var model = await repository.GetPublicLocalModelAsync(modelId, cancellationToken);
        if (model == null)
            return new NotFoundObjectResult("Model not found");

        return new OkObjectResult(model);
    }
}
