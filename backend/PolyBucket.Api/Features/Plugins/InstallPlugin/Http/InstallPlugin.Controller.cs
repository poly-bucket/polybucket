using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using PolyBucket.Api.Common;
using PolyBucket.Api.Features.ACL.Authorization;
using PolyBucket.Api.Features.ACL.Domain;
using PolyBucket.Api.Features.Plugins.Domain;
using PolyBucket.Api.Features.Plugins.InstallPlugin.Domain;

namespace PolyBucket.Api.Features.Plugins.InstallPlugin.Http;

[ApiController]
[Route("api/plugins")]
[Authorize]
[RequirePermission(PermissionConstants.PLUGIN_INSTALL)]
public class InstallPluginController(IInstallPluginService installPluginService) : ControllerBase
{
    private readonly IInstallPluginService _installPluginService = installPluginService;

    /// <summary>
    /// Installs a plugin from a trusted GitHub repository URL, GitHub source, or marketplace listing.
    /// </summary>
    [HttpPost("install")]
    [ProducesResponseType(typeof(PluginInstallationResult), StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status400BadRequest)]
    [ProducesResponseType(StatusCodes.Status401Unauthorized)]
    [ProducesResponseType(StatusCodes.Status403Forbidden)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    public async Task<ActionResult<PluginInstallationResult>> InstallPlugin(
        [FromBody] PluginInstallationRequest request,
        CancellationToken cancellationToken)
    {
        if (!Guid.TryParse(User.FindUserIdClaim(), out var installerUserId))
        {
            return Unauthorized();
        }

        var outcome = await _installPluginService.InstallAsync(request, installerUserId, cancellationToken);

        return outcome.HttpStatus switch
        {
            InstallPluginHttpStatus.Ok => Ok(outcome.Result),
            InstallPluginHttpStatus.NotFound => NotFound(outcome.ErrorBody),
            _ when outcome.Result != null => BadRequest(outcome.Result),
            _ => BadRequest(outcome.ErrorBody)
        };
    }
}