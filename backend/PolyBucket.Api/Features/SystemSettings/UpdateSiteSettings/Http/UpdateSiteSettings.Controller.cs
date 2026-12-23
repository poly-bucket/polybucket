using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using PolyBucket.Api.Features.ACL.Authorization;
using PolyBucket.Api.Features.ACL.Domain;
using PolyBucket.Api.Features.SystemSettings.UpdateSiteSettings.Domain;

namespace PolyBucket.Api.Features.SystemSettings.UpdateSiteSettings.Http;

[ApiController]
[Route("api/SystemSetup")]
[Authorize]
[RequirePermission(PermissionConstants.ADMIN_SYSTEM_SETTINGS)]
public class UpdateSiteSettingsController(IUpdateSiteSettingsService updateSiteSettingsService) : ControllerBase
{
    /// <summary>
    /// Updates site settings during first-time setup or administrative configuration.
    /// </summary>
    /// <param name="command">Site settings configuration</param>
    /// <returns>Update result</returns>
    [HttpPost("site-settings")]
    [ProducesResponseType(typeof(UpdateSiteSettingsResponse), StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status400BadRequest)]
    [ProducesResponseType(StatusCodes.Status401Unauthorized)]
    [ProducesResponseType(StatusCodes.Status403Forbidden)]
    public async Task<ActionResult<UpdateSiteSettingsResponse>> UpdateSiteSettings(
        [FromBody] UpdateSiteSettingsCommand command,
        CancellationToken cancellationToken)
    {
        if (!ModelState.IsValid)
        {
            return BadRequest(ModelState);
        }

        if (!command.IsValid(out var validationResults))
        {
            foreach (var validationResult in validationResults)
            {
                foreach (var memberName in validationResult.MemberNames)
                {
                    ModelState.AddModelError(memberName, validationResult.ErrorMessage ?? "Validation failed");
                }
            }
            return BadRequest(ModelState);
        }

        var result = await updateSiteSettingsService.UpdateSiteSettingsAsync(command, cancellationToken);

        if (!result.Success)
        {
            return BadRequest(result);
        }

        return Ok(result);
    }
}