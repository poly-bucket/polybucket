using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using PolyBucket.Api.Features.ACL.Authorization;
using PolyBucket.Api.Features.ACL.Domain;
using PolyBucket.Api.Features.SystemSettings.Services;
using PolyBucket.Api.Features.SystemSettings.UpdateMcpSettings.Domain;

namespace PolyBucket.Api.Features.SystemSettings.UpdateMcpSettings.Http;

[Authorize]
[ApiController]
[Route("api/system-settings/mcp")]
[RequirePermission(PermissionConstants.ADMIN_SYSTEM_SETTINGS)]
public class UpdateMcpSettingsController(IUpdateMcpSettingsService updateMcpSettingsService) : ControllerBase
{
    /// <summary>
    /// Update whether MCP is enabled in the admin portal.
    /// </summary>
    /// <param name="request">Portal enabled flag.</param>
    /// <returns>Update result.</returns>
    [HttpPut]
    [ProducesResponseType(200)]
    [ProducesResponseType(400)]
    [ProducesResponseType(401)]
    [ProducesResponseType(403)]
    [ProducesResponseType(409)]
    public async Task<IActionResult> UpdateMcpSettings(
        [FromBody] UpdateMcpSettingsRequestDto request,
        CancellationToken cancellationToken)
    {
        if (!ModelState.IsValid)
        {
            return BadRequest(ModelState);
        }

        var result = await updateMcpSettingsService.UpdateMcpSettingsAsync(
            new UpdateMcpPortalSettingsCommand { Enabled = request.Enabled },
            cancellationToken);

        if (result == UpdateMcpPortalSettingsResult.DeploymentDisabled)
        {
            return Conflict(new { message = "MCP is not enabled in deployment configuration. Set Mcp__Enabled=true and restart the API." });
        }

        return Ok(new { message = "MCP settings updated successfully" });
    }
}