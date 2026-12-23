using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using PolyBucket.Api.Features.ACL.Authorization;
using PolyBucket.Api.Features.ACL.Domain;
using PolyBucket.Api.Features.Federation.Http;
using PolyBucket.Api.Features.Federation.RegenerateFederationInviteCode.Domain;
using PolyBucket.Api.Features.Federation.RegenerateFederationInviteCode.Http;

namespace PolyBucket.Api.Features.Federation.RegenerateFederationInviteCode.Http;

[ApiController]
[Route("api/federation")]
[RequireFederationEnabled(FederationGateMode.Mutation)]
[Authorize]
[RequirePermission(PermissionConstants.ADMIN_SYSTEM_SETTINGS)]
[ApiExplorerSettings(GroupName = "v1")]
[Tags("Federation")]
public class RegenerateFederationInviteCodeController(IRegenerateFederationInviteCodeService service) : ControllerBase
{
    /// <summary>
    /// Replace this instance federation invite code.
    /// </summary>
    [HttpPost("invite-code/regenerate")]
    [ProducesResponseType(typeof(RegenerateFederationInviteCodeResponse), StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status400BadRequest)]
    [ProducesResponseType(StatusCodes.Status401Unauthorized)]
    [ProducesResponseType(StatusCodes.Status403Forbidden)]
    public async Task<ActionResult<RegenerateFederationInviteCodeResponse>> Regenerate(
        CancellationToken cancellationToken = default) =>
        await service.RegenerateAsync(cancellationToken);
}