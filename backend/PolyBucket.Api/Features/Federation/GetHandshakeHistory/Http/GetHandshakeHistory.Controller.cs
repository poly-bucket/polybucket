using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using PolyBucket.Api.Features.ACL.Authorization;
using PolyBucket.Api.Features.ACL.Domain;
using PolyBucket.Api.Features.Federation.GetHandshakeHistory.Domain;
using PolyBucket.Api.Features.Federation.Http;

namespace PolyBucket.Api.Features.Federation.GetHandshakeHistory.Http;

[ApiController]
[Route("api/federation/handshakes")]
[RequireFederationEnabled(FederationGateMode.AdminRead)]
[Authorize]
[ApiExplorerSettings(GroupName = "v1")]
[Tags("Federation")]
public class GetHandshakeHistoryController(IGetHandshakeHistoryService service) : ControllerBase
{
    /// <summary>
    /// List federation handshake history for this instance.
    /// </summary>
    /// <remarks>
    /// Returns handshake records stored locally, including outbound and inbound attempts.
    /// Requires admin system settings permission.
    /// </remarks>
    /// <response code="200">Returns handshake history, newest first.</response>
    /// <response code="401">Unauthorized — user not authenticated.</response>
    /// <response code="403">Forbidden — user lacks admin permissions.</response>
    [HttpGet]
    [RequirePermission(PermissionConstants.ADMIN_SYSTEM_SETTINGS)]
    [ProducesResponseType(typeof(List<FederationHandshakeHistoryItemDto>), 200)]
    [ProducesResponseType(401)]
    [ProducesResponseType(403)]
    public async Task<ActionResult<List<FederationHandshakeHistoryItemDto>>> GetHandshakeHistory(
        CancellationToken cancellationToken = default)
    {
        var items = await service.GetAllAsync(cancellationToken);
        return Ok(items.ToList());
    }
}