using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using PolyBucket.Api.Features.ModelModeration.GetModelModerationStatus.Domain;
using System;
using System.Security.Claims;
using System.Threading;
using System.Threading.Tasks;

namespace PolyBucket.Api.Features.ModelModeration.GetModelModerationStatus.Http;

[Authorize]
[ApiController]
[Route("api/models")]
public class GetModelModerationStatusController(IGetModelModerationStatusService service) : ControllerBase
{
    private readonly IGetModelModerationStatusService _service = service;

    /// <summary>
    /// Returns the moderation review state for a model.
    /// </summary>
    /// <param name="id">The model id.</param>
    /// <param name="cancellationToken">Cancellation token.</param>
    /// <response code="200">The review state. The reviewer name is empty when no person approved the model.</response>
    /// <response code="401">The caller is not signed in.</response>
    /// <response code="403">The caller is not the author, an admin, or a moderator.</response>
    /// <response code="404">The model does not exist.</response>
    [HttpGet("{id:guid}/moderation-status")]
    [ProducesResponseType(typeof(GetModelModerationStatusResponseDto), StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status401Unauthorized)]
    [ProducesResponseType(StatusCodes.Status403Forbidden)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    public async Task<ActionResult<GetModelModerationStatusResponseDto>> GetModelModerationStatus(
        Guid id,
        CancellationToken cancellationToken = default)
    {
        if (!Guid.TryParse(User.FindFirst(ClaimTypes.NameIdentifier)?.Value, out var callerId))
        {
            return Unauthorized();
        }

        var result = await _service.GetAsync(id, callerId, cancellationToken);
        return result.Access switch
        {
            GetModelModerationStatusAccess.Success => Ok(new GetModelModerationStatusResponseDto
            {
                Status = result.Status,
                SubmittedAt = result.SubmittedAt,
                ReviewedAt = result.ReviewedAt,
                ReviewedByUsername = result.ReviewedByUsername
            }),
            GetModelModerationStatusAccess.Forbidden => StatusCode(StatusCodes.Status403Forbidden),
            _ => NotFound()
        };
    }
}
