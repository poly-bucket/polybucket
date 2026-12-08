using System.Security.Claims;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using PolyBucket.Api.Features.Federation.Http;
using PolyBucket.Api.Features.Federation.RegenerateFederationInviteCode.Domain;
using PolyBucket.Api.Features.Federation.RegenerateFederationInviteCode.Http;

namespace PolyBucket.Api.Features.Federation.RegenerateFederationInviteCode.Http;

[ApiController]
[Route("api/federation")]
[RequireFederationEnabled(FederationGateMode.Mutation)]
[Authorize]
[ApiExplorerSettings(GroupName = "v1")]
[Tags("Federation")]
public class RegenerateFederationInviteCodeController(IRegenerateFederationInviteCodeService service) : ControllerBase
{
    private static readonly string[] AdminRoleClaimTypes =
    [
        ClaimTypes.Role,
        "role",
        "roles",
        "http://schemas.microsoft.com/ws/2008/06/identity/claims/role"
    ];

  private bool IsAdminRequest() =>
        User.Claims.Any(claim =>
            AdminRoleClaimTypes.Contains(claim.Type, StringComparer.OrdinalIgnoreCase)
            && string.Equals(claim.Value, "Admin", StringComparison.OrdinalIgnoreCase));

    /// <summary>
    /// Replace this instance federation invite code.
    /// </summary>
    [HttpPost("invite-code/regenerate")]
    [ProducesResponseType(typeof(RegenerateFederationInviteCodeResponse), 200)]
    [ProducesResponseType(400)]
    [ProducesResponseType(401)]
    [ProducesResponseType(403)]
    public async Task<ActionResult<RegenerateFederationInviteCodeResponse>> Regenerate(
        CancellationToken cancellationToken = default)
    {
        if (!IsAdminRequest())
        {
            return Forbid();
        }

        return await service.RegenerateAsync(cancellationToken);
    }
}