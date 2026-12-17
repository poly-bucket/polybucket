using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using PolyBucket.Api.Features.Federation.GetCatalog.Http;
using PolyBucket.Api.Features.Federation.GetCatalogModel.Domain;
using PolyBucket.Api.Features.Federation.Http;

namespace PolyBucket.Api.Features.Federation.GetCatalogModel.Http;

[ApiController]
[Route("api/federation/catalog")]
[RequireFederationEnabled(FederationGateMode.Peer)]
[AllowAnonymous]
[ApiExplorerSettings(GroupName = "v1")]
[Tags("Federation Catalog")]
public class GetCatalogModelController(IGetCatalogModelService service) : ControllerBase
{
    /// <summary>
    /// Get one public local model from the catalog for a connected federated instance
    /// </summary>
    [HttpGet("models/{id:guid}")]
    [ProducesResponseType(typeof(CatalogModelDto), 200)]
    [ProducesResponseType(401)]
    [ProducesResponseType(404)]
    public async Task<ActionResult<CatalogModelDto>> GetCatalogModel(
        Guid id,
        CancellationToken cancellationToken = default)
    {
        var authHeader = Request.Headers.Authorization.FirstOrDefault();
        return await service.GetModelAsync(id, authHeader, cancellationToken);
    }
}
