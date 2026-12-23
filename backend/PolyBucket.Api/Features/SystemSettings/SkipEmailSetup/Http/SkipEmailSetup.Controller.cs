using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using PolyBucket.Api.Features.ACL.Authorization;
using PolyBucket.Api.Features.ACL.Domain;
using PolyBucket.Api.Features.SystemSettings.SkipEmailSetup.Domain;

namespace PolyBucket.Api.Features.SystemSettings.SkipEmailSetup.Http;

[ApiController]
[Route("api/SystemSetup")]
[Authorize]
[RequirePermission(PermissionConstants.ADMIN_SYSTEM_SETTINGS)]
public class SkipEmailSetupController(ISkipEmailSetupService skipEmailSetupService) : ControllerBase
{
    /// <summary>
    /// Marks the optional email setup step as skipped during first-time setup.
    /// </summary>
    [HttpPost("skip-email")]
    [ProducesResponseType(typeof(SkipEmailSetupResponse), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(SkipEmailSetupResponse), StatusCodes.Status400BadRequest)]
    [ProducesResponseType(StatusCodes.Status401Unauthorized)]
    [ProducesResponseType(StatusCodes.Status403Forbidden)]
    public async Task<ActionResult<SkipEmailSetupResponse>> SkipEmailSetup(CancellationToken cancellationToken)
    {
        var result = await skipEmailSetupService.SkipEmailSetupAsync(new SkipEmailSetupCommand(), cancellationToken);
        if (!result.Success)
        {
            return BadRequest(result);
        }

        return Ok(result);
    }
}