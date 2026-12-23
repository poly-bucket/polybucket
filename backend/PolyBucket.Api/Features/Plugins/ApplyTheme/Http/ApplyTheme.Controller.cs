using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using PolyBucket.Api.Features.ACL.Authorization;
using PolyBucket.Api.Features.ACL.Domain;
using PolyBucket.Api.Features.Plugins.ApplyTheme.Domain;
using PolyBucket.Api.Features.Plugins.Domain;

namespace PolyBucket.Api.Features.Plugins.ApplyTheme.Http;

[ApiController]
[Route("api/plugins/themes")]
[Authorize]
[RequirePermission(PermissionConstants.PLUGIN_CONFIGURE)]
public class ApplyThemeController(IApplyThemeService service) : ControllerBase
{
    /// <summary>
    /// Applies an installed theme plugin.
    /// </summary>
    [HttpPost("{pluginId}/apply")]
    [ProducesResponseType(typeof(ThemeApplicationResult), StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status400BadRequest)]
    [ProducesResponseType(StatusCodes.Status401Unauthorized)]
    [ProducesResponseType(StatusCodes.Status403Forbidden)]
    public ActionResult<ThemeApplicationResult> ApplyTheme(string pluginId)
    {
        var outcome = service.Apply(pluginId);
        return outcome.Status == ThemeRequestStatus.BadRequest ? BadRequest(outcome.ErrorBody) : Ok(outcome.Value);
    }
}