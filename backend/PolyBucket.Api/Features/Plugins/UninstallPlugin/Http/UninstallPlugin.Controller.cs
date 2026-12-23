using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using PolyBucket.Api.Features.ACL.Authorization;
using PolyBucket.Api.Features.ACL.Domain;
using PolyBucket.Api.Features.Plugins.UninstallPlugin.Domain;

namespace PolyBucket.Api.Features.Plugins.UninstallPlugin.Http;

[ApiController]
[Route("api/plugins")]
[Authorize]
[RequirePermission(PermissionConstants.PLUGIN_MANAGE)]
public class UninstallPluginController(IUninstallPluginService uninstallPluginService) : ControllerBase
{
    private readonly IUninstallPluginService _uninstallPluginService = uninstallPluginService;

    /// <summary>
    /// Uninstalls an installed plugin by identifier.
    /// </summary>
    [HttpDelete("{pluginId}")]
    [ProducesResponseType(StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status400BadRequest)]
    [ProducesResponseType(StatusCodes.Status401Unauthorized)]
    [ProducesResponseType(StatusCodes.Status403Forbidden)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    public async Task<ActionResult> UninstallPlugin(string pluginId, CancellationToken cancellationToken)
    {
        var outcome = await _uninstallPluginService.UninstallAsync(pluginId, cancellationToken);

        return outcome.Status switch
        {
            UninstallPluginStatus.BadRequest => BadRequest(new { message = "Plugin ID is required" }),
            UninstallPluginStatus.NotFound => NotFound(new { message = $"Plugin {pluginId} not found" }),
            _ => Ok(new { message = $"Plugin {pluginId} uninstalled successfully" })
        };
    }
}