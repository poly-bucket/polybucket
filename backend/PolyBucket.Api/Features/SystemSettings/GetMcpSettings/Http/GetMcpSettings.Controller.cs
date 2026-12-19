using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using PolyBucket.Api.Features.ACL.Authorization;
using PolyBucket.Api.Features.ACL.Domain;
using PolyBucket.Api.Features.SystemSettings.GetMcpSettings.Domain;
using PolyBucket.Api.Features.SystemSettings.Services;

namespace PolyBucket.Api.Features.SystemSettings.GetMcpSettings.Http;

[Authorize]
[ApiController]
[Route("api/system-settings/mcp")]
[RequirePermission(PermissionConstants.ADMIN_SYSTEM_SETTINGS)]
public class GetMcpSettingsController(IGetMcpSettingsService getMcpSettingsService) : ControllerBase
{
    /// <summary>
    /// Get MCP portal settings and deployment capability.
    /// </summary>
    /// <returns>MCP enabled state, deployment flag, and endpoint path.</returns>
    [HttpGet]
    [ProducesResponseType(200, Type = typeof(McpPortalSettings))]
    [ProducesResponseType(401)]
    [ProducesResponseType(403)]
    public async Task<ActionResult<McpPortalSettings>> GetMcpSettings(CancellationToken cancellationToken)
    {
        return Ok(await getMcpSettingsService.GetMcpSettingsAsync(cancellationToken));
    }
}