using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using PolyBucket.Api.Features.Federation.Http;
using PolyBucket.Api.Features.Federation.RenewPeerToken.Domain;
using PolyBucket.Api.Features.Federation.RenewPeerToken.Http;

namespace PolyBucket.Api.Features.Federation.RenewPeerToken.Http;

[ApiController]
[Route("api/federation/token")]
[RequireFederationEnabled(FederationGateMode.Peer)]
[AllowAnonymous]
[ApiExplorerSettings(GroupName = "v1")]
[Tags("Federation")]
public class RenewPeerTokenController(IRenewPeerTokenService service) : ControllerBase
{
    /// <summary>
    /// Accept a renewed peer token from a connected federated instance
    /// </summary>
    [HttpPost("renew")]
    [ProducesResponseType(typeof(RenewPeerTokenResponse), 200)]
    [ProducesResponseType(400)]
    [ProducesResponseType(401)]
    [ProducesResponseType(404)]
    public async Task<ActionResult<RenewPeerTokenResponse>> Renew(
        [FromBody] RenewPeerTokenRequest request,
        CancellationToken cancellationToken = default)
    {
        return await service.RenewAsync(request, Request.Headers.Authorization, cancellationToken);
    }
}