using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using PolyBucket.Api.Features.ACL.Authorization;
using PolyBucket.Api.Features.ACL.Domain;
using PolyBucket.Api.Features.ThemeManagement.SetActiveTheme.Domain;
using PolyBucket.Api.Features.ThemeManagement.SetActiveTheme.Http;

namespace PolyBucket.Api.Features.ThemeManagement.SetActiveTheme.Http;

[ApiController]
[Route("api/theme-management")]
[Authorize]
[RequirePermission(PermissionConstants.ADMIN_SYSTEM_SETTINGS)]
public class SetActiveThemeController(ISetActiveThemeService service) : ControllerBase
{
    /// <summary>
    /// Set a theme as active.
    /// </summary>
    [HttpPost("themes/{themeId}/activate")]
    [ProducesResponseType(typeof(SetActiveThemeResponse), StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status400BadRequest)]
    public async Task<ActionResult<SetActiveThemeResponse>> SetActiveTheme(string themeId, CancellationToken cancellationToken)
    {
        if (!int.TryParse(themeId, out var themeIdValue))
        {
            return BadRequest("Theme id must be an integer");
        }

        var result = await service.SetActiveThemeAsync(themeIdValue, cancellationToken);
        return result.Success ? Ok(result) : BadRequest(result);
    }
}
