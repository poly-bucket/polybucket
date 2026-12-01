using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using PolyBucket.Api.Features.ACL.Authorization;
using PolyBucket.Api.Features.ACL.Domain;
using PolyBucket.Api.Features.SystemSettings.SetFileTypeUploadLimits.Domain;

namespace PolyBucket.Api.Features.SystemSettings.SetFileTypeUploadLimits.Http;

[ApiController]
[Route("api/system-settings/file-settings")]
[Authorize]
[RequirePermission(PermissionConstants.ADMIN_SYSTEM_SETTINGS)]
public class SetFileTypeUploadLimitsController(ISetFileTypeUploadLimitsService setFileTypeUploadLimitsService) : ControllerBase
{
    private readonly ISetFileTypeUploadLimitsService _setFileTypeUploadLimitsService = setFileTypeUploadLimitsService;

    /// <summary>
    /// Set or clear the per-extension upload quota for selected file types, or for every file type.
    /// </summary>
    /// <param name="command">Target file types and the type file limit. A null limit clears the quota.</param>
    /// <param name="cancellationToken">Request cancellation token.</param>
    /// <returns>Per-item update results</returns>
    [HttpPost("upload-limits")]
    [ProducesResponseType(200, Type = typeof(SetFileTypeUploadLimitsResponse))]
    [ProducesResponseType(400)]
    [ProducesResponseType(401)]
    [ProducesResponseType(403)]
    public async Task<ActionResult<SetFileTypeUploadLimitsResponse>> SetFileTypeUploadLimits(
        [FromBody] SetFileTypeUploadLimitsCommand command,
        CancellationToken cancellationToken)
    {
        if (!command.ApplyToAll && (command.Ids == null || command.Ids.Count == 0))
        {
            return BadRequest("At least one file type id is required");
        }

        if (command.MaxPerUpload is int maxPerUpload && (maxPerUpload < 1 || maxPerUpload > 1000))
        {
            return BadRequest("Max per upload must be between 1 and 1000");
        }

        var result = await _setFileTypeUploadLimitsService.SetLimitsAsync(command, cancellationToken);
        return Ok(result);
    }
}
