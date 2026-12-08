using System.Security.Claims;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using PolyBucket.Api.Features.ACL.Authorization;
using PolyBucket.Api.Features.Federation.Http;
using PolyBucket.Api.Features.Federation.SyncFederatedInstance.Domain;
using PolyBucket.Api.Features.Federation.SyncFederatedInstance.Http;

namespace PolyBucket.Api.Features.Federation.SyncFederatedInstance.Http;

[ApiController]
[Route("api/federation/instances")]
[RequireFederationEnabled(FederationGateMode.Mutation)]
[Authorize]
[ApiExplorerSettings(GroupName = "v1")]
[Tags("Federation")]
public class SyncFederatedInstanceController(IFederationCatalogSyncService syncService) : ControllerBase
{
    [HttpPost("{id:guid}/sync")]
    [RequirePermission(PermissionConstants.ADMIN_SYSTEM_SETTINGS)]
    [ProducesResponseType(typeof(SyncFederatedInstanceResponse), 200)]
    [ProducesResponseType(401)]
    [ProducesResponseType(403)]
    [ProducesResponseType(404)]
    [ProducesResponseType(409)]
    [ProducesResponseType(422)]
    public async Task<ActionResult<SyncFederatedInstanceResponse>> SyncFederatedInstance(
        Guid id,
        CancellationToken cancellationToken = default)
    {
        var userIdClaim = User.FindFirstValue(ClaimTypes.NameIdentifier);
        var actorUserId = Guid.TryParse(userIdClaim, out var parsed) ? parsed : Guid.Empty;
        return await syncService.SyncInstanceAsync(id, actorUserId, cancellationToken);
    }
}
