using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using PolyBucket.Api.Common;
using PolyBucket.Api.Features.ACL.Authorization;
using PolyBucket.Api.Features.ACL.Domain;
using PolyBucket.Api.Features.SystemSettings.ApplyStorageSetup.Domain;

namespace PolyBucket.Api.Features.SystemSettings.ApplyStorageSetup.Http;

[ApiController]
[Route("api/SystemSetup")]
[Authorize]
[RequirePermission(PermissionConstants.ADMIN_SYSTEM_SETTINGS)]
public class ApplyStorageSetupController(IApplyStorageSetupService applyStorageSetupService) : ControllerBase
{
    /// <summary>
    /// Restarts the API so object storage settings loaded from the database take effect.
    /// </summary>
    [HttpPost("apply-storage")]
    [ProducesResponseType(typeof(ApplyStorageSetupResponse), StatusCodes.Status202Accepted)]
    [ProducesResponseType(typeof(ApplyStorageSetupResponse), StatusCodes.Status400BadRequest)]
    [ProducesResponseType(StatusCodes.Status401Unauthorized)]
    [ProducesResponseType(StatusCodes.Status403Forbidden)]
    public async Task<ActionResult<ApplyStorageSetupResponse>> ApplyStorageSetup(CancellationToken cancellationToken)
    {
        if (!Guid.TryParse(User.FindUserIdClaim(), out var userId))
        {
            return Unauthorized();
        }

        var result = await applyStorageSetupService.ApplyStorageSetupAsync(
            new ApplyStorageSetupCommand { TriggeredByUserId = userId },
            cancellationToken);
        if (!result.Success)
        {
            return BadRequest(result);
        }

        return Accepted(result);
    }
}