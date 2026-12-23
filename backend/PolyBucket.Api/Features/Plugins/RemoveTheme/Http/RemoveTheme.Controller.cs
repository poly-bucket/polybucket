using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using PolyBucket.Api.Features.ACL.Authorization;
using PolyBucket.Api.Features.ACL.Domain;
using PolyBucket.Api.Features.Plugins.ApplyTheme.Domain;
using PolyBucket.Api.Features.Plugins.Domain;
using PolyBucket.Api.Features.Plugins.RemoveTheme.Domain;

namespace PolyBucket.Api.Features.Plugins.RemoveTheme.Http;

[ApiController]
[Route("api/plugins/themes")]
[Authorize]
[RequirePermission(PermissionConstants.PLUGIN_CONFIGURE)]
public class RemoveThemeController(IRemoveThemeService service) : ControllerBase
{
    /// <summary>
    /// Removes an active theme plugin from the site.
    /// </summary>
    [HttpDelete("{pluginId}")]
    [ProducesResponseType(typeof(ThemeApplicationResult), StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status400BadRequest)]
    [ProducesResponseType(StatusCodes.Status401Unauthorized)]
    [ProducesResponseType(StatusCodes.Status403Forbidden)]
    public async Task<ActionResult<ThemeApplicationResult>> RemoveTheme(string pluginId)
    {
        var outcome = await service.RemoveAsync(pluginId);
        return outcome.Status == ThemeRequestStatus.BadRequest ? BadRequest(outcome.Value) : Ok(outcome.Value);
    }
}