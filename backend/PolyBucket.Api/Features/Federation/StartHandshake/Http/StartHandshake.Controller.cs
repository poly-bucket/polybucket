using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using PolyBucket.Api.Features.ACL.Authorization;
using PolyBucket.Api.Features.ACL.Domain;
using PolyBucket.Api.Features.Federation.Http;
using PolyBucket.Api.Features.Federation.StartHandshake.Domain;
using PolyBucket.Api.Features.Federation.StartHandshake.Http;

namespace PolyBucket.Api.Features.Federation.StartHandshake.Http;

[ApiController]
[Route("api/federation/handshake")]
[RequireFederationEnabled(FederationGateMode.Mutation)]
[Authorize]
[RequirePermission(PermissionConstants.ADMIN_SYSTEM_SETTINGS)]
[ApiExplorerSettings(GroupName = "v1")]
[Tags("Federation Handshake")]
public class StartHandshakeController(IStartHandshakeService service) : ControllerBase
{
    /// <summary>
    /// Initiate an outbound federation handshake with a remote public instance URL.
    /// </summary>
    [HttpPost("start")]
    [ProducesResponseType(typeof(StartHandshakeResponse), 200)]
    [ProducesResponseType(400)]
    [ProducesResponseType(401)]
    [ProducesResponseType(403)]
    [ProducesResponseType(422)]
    [ProducesResponseType(503)]
    public async Task<ActionResult<StartHandshakeResponse>> Start(
        [FromBody] StartHandshakeRequest request,
        CancellationToken cancellationToken = default)
    {
        return await service.StartAsync(request, cancellationToken);
    }
}