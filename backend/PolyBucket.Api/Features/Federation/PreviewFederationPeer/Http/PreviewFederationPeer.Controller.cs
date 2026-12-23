using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using PolyBucket.Api.Features.ACL.Authorization;
using PolyBucket.Api.Features.ACL.Domain;
using PolyBucket.Api.Features.Federation.Http;
using PolyBucket.Api.Features.Federation.PreviewFederationPeer.Domain;
using PolyBucket.Api.Features.Federation.PreviewFederationPeer.Http;

namespace PolyBucket.Api.Features.Federation.PreviewFederationPeer.Http;

[ApiController]
[Route("api/federation/handshake")]
[RequireFederationEnabled(FederationGateMode.Mutation)]
[Authorize]
[RequirePermission(PermissionConstants.ADMIN_SYSTEM_SETTINGS)]
[ApiExplorerSettings(GroupName = "v1")]
[Tags("Federation Handshake")]
public class PreviewFederationPeerController(IPreviewFederationPeerService service) : ControllerBase
{
    /// <summary>
    /// Preview a remote PolyBucket instance identity before starting a federation handshake.
    /// </summary>
    /// <remarks>
    /// Fetches the peer well-known document over HTTPS. Does not create handshake records.
    /// Requires federation to be enabled and an admin role.
    /// </remarks>
    [HttpPost("preview")]
    [ProducesResponseType(typeof(PreviewFederationPeerResponse), 200)]
    [ProducesResponseType(400)]
    [ProducesResponseType(401)]
    [ProducesResponseType(403)]
    [ProducesResponseType(422)]
    [ProducesResponseType(503)]
    public async Task<ActionResult<PreviewFederationPeerResponse>> Preview(
        [FromBody] PreviewFederationPeerRequest request,
        CancellationToken cancellationToken = default)
    {
        return await service.PreviewAsync(request, cancellationToken);
    }
}