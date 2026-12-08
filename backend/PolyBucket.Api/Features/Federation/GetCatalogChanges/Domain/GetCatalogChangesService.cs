using Microsoft.AspNetCore.Mvc;
using PolyBucket.Api.Features.Federation.GetCatalogChanges.Http;
using PolyBucket.Api.Features.Federation.GetCatalogChanges.Repository;
using PolyBucket.Api.Features.Federation.Services;

namespace PolyBucket.Api.Features.Federation.GetCatalogChanges.Domain;

public interface IGetCatalogChangesService
{
    Task<ActionResult<CatalogChangesResponse>> GetChangesAsync(DateTime since, string? authorizationHeader, CancellationToken cancellationToken = default);
}

public class GetCatalogChangesService(
    IGetCatalogChangesRepository repository,
    IFederationPeerTokenValidator peerTokenValidator) : IGetCatalogChangesService
{
    public async Task<ActionResult<CatalogChangesResponse>> GetChangesAsync(DateTime since, string? authorizationHeader, CancellationToken cancellationToken = default)
    {
        var peer = await peerTokenValidator.ValidateAuthorizationHeaderAsync(authorizationHeader, cancellationToken);
        if (peer == null)
            return new UnauthorizedObjectResult("Valid federation token required");

        var response = await repository.GetChangesAsync(since, cancellationToken);
        return new OkObjectResult(response);
    }
}
