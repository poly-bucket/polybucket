using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using PolyBucket.Api.Features.ACL.Authorization;
using PolyBucket.Api.Features.Federation.GetStagedFederatedModels.Domain;
using PolyBucket.Api.Features.Federation.GetStagedFederatedModels.Http;
using PolyBucket.Api.Features.Federation.Http;

namespace PolyBucket.Api.Features.Federation.GetStagedFederatedModels.Http;

[ApiController]
[Route("api/federation/instances")]
[RequireFederationEnabled(FederationGateMode.AdminRead)]
[Authorize]
[ApiExplorerSettings(GroupName = "v1")]
[Tags("Federation")]
public class GetStagedFederatedModelsController(IGetStagedFederatedModelsService service) : ControllerBase
{
    [HttpGet("{id:guid}/catalog")]
    [RequirePermission(PermissionConstants.ADMIN_SYSTEM_SETTINGS)]
    [ProducesResponseType(typeof(List<StagedFederatedModelDto>), 200)]
    [ProducesResponseType(401)]
    [ProducesResponseType(403)]
    [ProducesResponseType(404)]
    public async Task<ActionResult<List<StagedFederatedModelDto>>> GetStagedFederatedModels(
        Guid id,
        CancellationToken cancellationToken = default)
    {
        return await service.GetByInstanceAsync(id, cancellationToken);
    }
}
