using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using PolyBucket.Api.Features.ACL.Authorization;
using PolyBucket.Api.Features.ACL.Domain;
using PolyBucket.Api.Features.Plugins.ApplyTheme.Domain;
using PolyBucket.Api.Features.Plugins.Domain;
using PolyBucket.Api.Features.Plugins.UpdateThemeSettings.Domain;

namespace PolyBucket.Api.Features.Plugins.UpdateThemeSettings.Http;

[ApiController]
[Route("api/plugins/themes")]
[Authorize]
[RequirePermission(PermissionConstants.PLUGIN_CONFIGURE)]
public class UpdateThemeSettingsController(IUpdateThemeSettingsService service) : ControllerBase
{
    /// <summary>
    /// Updates settings for an active theme plugin.
    /// </summary>
    [HttpPut("{pluginId}/settings")]
    [ProducesResponseType(typeof(ThemeApplicationResult), StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status400BadRequest)]
    [ProducesResponseType(StatusCodes.Status401Unauthorized)]
    [ProducesResponseType(StatusCodes.Status403Forbidden)]
    public async Task<ActionResult<ThemeApplicationResult>> UpdateThemeSettings(string pluginId, [FromBody] ThemeSettings settings)
    {
        var outcome = await service.UpdateAsync(pluginId, settings);
        return outcome.Status == ThemeRequestStatus.BadRequest ? BadRequest(outcome.Value) : Ok(outcome.Value);
    }
}