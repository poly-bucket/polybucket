using System;
using System.Security.Claims;
using System.Threading;
using System.Threading.Tasks;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using PolyBucket.Api.Features.Users.GetLikeHistory.Domain;

namespace PolyBucket.Api.Features.Users.GetLikeHistory.Http;

[ApiController]
[Route("api/users")]
[Authorize]
public class GetLikeHistoryController(IGetLikeHistoryService getLikeHistoryService) : ControllerBase
{
    /// <summary>
    /// Get the daily count of models that the authenticated profile owner likes.
    /// </summary>
    /// <param name="userId">The profile owner. Must be the authenticated user.</param>
    /// <param name="days">The window size in days. Allowed values are 7, 30, or 90.</param>
    /// <param name="cancellationToken">The request cancellation token.</param>
    /// <response code="200">One point for each UTC day in the window.</response>
    /// <response code="400">The window size is not 7, 30, or 90.</response>
    /// <response code="401">The request is not authenticated.</response>
    /// <response code="403">The authenticated user is not the profile owner.</response>
    /// <response code="404">The user does not exist.</response>
    [HttpGet("{userId}/likes/history")]
    [ProducesResponseType(200, Type = typeof(GetLikeHistoryResult))]
    [ProducesResponseType(400)]
    [ProducesResponseType(401)]
    [ProducesResponseType(403)]
    [ProducesResponseType(404)]
    public async Task<ActionResult<GetLikeHistoryResult>> GetLikeHistory(
        [FromRoute] Guid userId,
        [FromQuery] int days = 30,
        CancellationToken cancellationToken = default)
    {
        if (!TryGetCurrentUserId(out var requestingUserId))
        {
            return Unauthorized();
        }

        var query = new GetLikeHistoryQuery
        {
            UserId = userId,
            Days = days,
            RequestingUserId = requestingUserId
        };

        var (outcome, result) = await getLikeHistoryService.GetHistoryAsync(query, cancellationToken);
        return outcome switch
        {
            GetLikeHistoryOutcome.Success => Ok(result),
            GetLikeHistoryOutcome.InvalidDays => BadRequest(new { message = "Days must be 7, 30, or 90" }),
            GetLikeHistoryOutcome.UserNotFound => NotFound(new { message = "User not found" }),
            GetLikeHistoryOutcome.Forbidden => StatusCode(403, new { message = "You can only view your own like history" }),
            _ => StatusCode(500, new { message = "An error occurred" })
        };
    }

    private bool TryGetCurrentUserId(out Guid userId)
    {
        userId = default;
        var claim = User.FindFirstValue(ClaimTypes.NameIdentifier);
        return Guid.TryParse(claim, out userId);
    }
}
