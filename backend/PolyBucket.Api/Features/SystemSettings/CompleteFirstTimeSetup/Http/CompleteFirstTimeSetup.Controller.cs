using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using PolyBucket.Api.Features.ACL.Authorization;
using PolyBucket.Api.Features.ACL.Domain;
using PolyBucket.Api.Features.SystemSettings.CompleteFirstTimeSetup.Domain;

namespace PolyBucket.Api.Features.SystemSettings.CompleteFirstTimeSetup.Http;

[ApiController]
[Route("api/SystemSetup")]
[Authorize]
[RequirePermission(PermissionConstants.ADMIN_SYSTEM_SETTINGS)]
public class CompleteFirstTimeSetupController(ICompleteFirstTimeSetupService completeFirstTimeSetupService) : ControllerBase
{
    /// <summary>
    /// Complete the first-time setup process
    /// </summary>
    /// <returns>Completion result</returns>
    [HttpPost("complete")]
    [ProducesResponseType(typeof(CompleteFirstTimeSetupResponse), StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status400BadRequest)]
    [ProducesResponseType(StatusCodes.Status401Unauthorized)]
    [ProducesResponseType(StatusCodes.Status403Forbidden)]
    public async Task<ActionResult<CompleteFirstTimeSetupResponse>> CompleteSetup(CancellationToken cancellationToken)
    {
        var result = await completeFirstTimeSetupService.CompleteFirstTimeSetupAsync(new CompleteFirstTimeSetupCommand(), cancellationToken);

        if (!result.Success)
        {
            return BadRequest(result);
        }

        return Ok(result);
    }
}