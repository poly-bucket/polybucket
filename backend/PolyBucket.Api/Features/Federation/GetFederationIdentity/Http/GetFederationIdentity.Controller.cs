using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using PolyBucket.Api.Features.Federation.GetFederationIdentity.Domain;
using PolyBucket.Api.Features.Federation.GetFederationIdentity.Http;
using PolyBucket.Api.Features.Federation.Http;

namespace PolyBucket.Api.Features.Federation.GetFederationIdentity.Http;

[ApiController]
[Route("api/federation")]
[RequireFederationEnabled(FederationGateMode.Peer)]
[AllowAnonymous]
[ApiExplorerSettings(GroupName = "v1")]
[Tags("Federation")]
public class GetFederationIdentityController(IGetFederationIdentityService service) : ControllerBase
{
    /// <summary>
    /// Public federation identity for peer discovery (no secrets).
    /// </summary>
    [HttpGet("identity")]
    [ProducesResponseType(typeof(FederationIdentityResponse), 200)]
    [ProducesResponseType(403)]
    [ProducesResponseType(503)]
    public async Task<ActionResult<FederationIdentityResponse>> GetIdentity(CancellationToken cancellationToken = default)
    {
        return await service.GetIdentityAsync(cancellationToken);
    }
}