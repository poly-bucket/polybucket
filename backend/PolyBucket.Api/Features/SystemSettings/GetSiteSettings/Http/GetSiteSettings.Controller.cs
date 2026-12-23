using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using PolyBucket.Api.Features.ACL.Authorization;
using PolyBucket.Api.Features.ACL.Domain;
using PolyBucket.Api.Features.SystemSettings.GetSiteSettings.Domain;

namespace PolyBucket.Api.Features.SystemSettings.GetSiteSettings.Http;

[ApiController]
[Route("api/SystemSetup")]
[Authorize]
[RequirePermission(PermissionConstants.ADMIN_SYSTEM_SETTINGS)]
public class GetSiteSettingsController(IGetSiteSettingsService getSiteSettingsService) : ControllerBase
{
    /// <summary>
    /// Get current site settings for administration
    /// </summary>
    /// <returns>Site settings configuration</returns>
    [HttpGet("site-settings")]
    [ProducesResponseType(typeof(GetSiteSettingsResponse), StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status400BadRequest)]
    [ProducesResponseType(StatusCodes.Status401Unauthorized)]
    [ProducesResponseType(StatusCodes.Status403Forbidden)]
    public async Task<ActionResult<GetSiteSettingsResponse>> GetSiteSettings(CancellationToken cancellationToken)
    {
        var result = await getSiteSettingsService.GetSiteSettingsAsync(new GetSiteSettingsQuery(), cancellationToken);

        if (!result.Success)
        {
            return BadRequest(result);
        }

        return Ok(result);
    }
}