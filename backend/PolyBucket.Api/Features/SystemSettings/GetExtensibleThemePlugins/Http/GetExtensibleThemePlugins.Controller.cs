using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using PolyBucket.Api.Common.Plugins;
using PolyBucket.Api.Features.ACL.Authorization;
using PolyBucket.Api.Features.ACL.Domain;
using PolyBucket.Api.Features.SystemSettings.GetExtensibleThemePlugins.Domain;

namespace PolyBucket.Api.Features.SystemSettings.GetExtensibleThemePlugins.Http;

[ApiController]
[Route("api/system-settings/extensible-theme")]
[Authorize]
[RequirePermission(PermissionConstants.ADMIN_SYSTEM_SETTINGS)]
public class GetExtensibleThemePluginsController(IGetExtensibleThemePluginsService service) : ControllerBase
{
    [HttpGet("plugins")]
    [ProducesResponseType(typeof(IEnumerable<IThemePlugin>), 200)]
    public async Task<ActionResult<IEnumerable<IThemePlugin>>> GetThemePlugins(CancellationToken cancellationToken)
    {
        return Ok(await service.GetExtensibleThemePluginsAsync(cancellationToken));
    }
}
