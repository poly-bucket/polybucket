using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using PolyBucket.Api.Features.Federation.GetCatalogModelFile.Domain;
using PolyBucket.Api.Features.Federation.Http;

namespace PolyBucket.Api.Features.Federation.GetCatalogModelFile.Http;

[ApiController]
[Route("api/federation/catalog")]
[RequireFederationEnabled(FederationGateMode.Peer)]
[AllowAnonymous]
[ApiExplorerSettings(GroupName = "v1")]
[Tags("Federation Catalog")]
public class GetCatalogModelFileController(IGetCatalogModelFileService service) : ControllerBase
{
    [HttpGet("models/{modelId:guid}/files/{fileId:guid}")]
    [ProducesResponseType(typeof(FileStreamResult), 200)]
    [ProducesResponseType(401)]
    [ProducesResponseType(404)]
    public async Task<IActionResult> GetCatalogModelFile(
        Guid modelId,
        Guid fileId,
        CancellationToken cancellationToken = default)
    {
        var authHeader = Request.Headers.Authorization.FirstOrDefault();
        return await service.GetFileAsync(modelId, fileId, authHeader, cancellationToken);
    }
}
