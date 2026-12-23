using System;
using System.Threading;
using System.Threading.Tasks;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using PolyBucket.Api.Features.Comments.Http;
using PolyBucket.Api.Features.Comments.ReportComment.Domain;

namespace PolyBucket.Api.Features.Comments.ReportComment.Http;

[ApiController]
[Route("api/comments")]
[Authorize]
[ServiceFilter(typeof(RequireCommentsWriteAccessFilter))]
public class ReportCommentController(IReportCommentService reportCommentService) : ControllerBase
{
    /// <summary>
    /// Reports a comment to the moderators.
    /// </summary>
    /// <param name="commentId">The comment id.</param>
    /// <param name="request">The report category and optional details.</param>
    /// <param name="cancellationToken">Cancellation token.</param>
    /// <response code="200">The report was submitted.</response>
    /// <response code="400">The report could not be submitted.</response>
    /// <response code="401">The caller is not signed in.</response>
    /// <response code="403">Reporting is disabled on this site.</response>
    /// <response code="404">The comment does not exist or the caller cannot view its target.</response>
    [HttpPost("{commentId:guid}/report")]
    [ProducesResponseType(StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status400BadRequest)]
    [ProducesResponseType(StatusCodes.Status401Unauthorized)]
    [ProducesResponseType(StatusCodes.Status403Forbidden)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    public async Task<IActionResult> ReportComment(Guid commentId, [FromBody] ReportCommentRequest request, CancellationToken cancellationToken)
    {
        var userId = User.GetCommentUserId();
        if (userId == null)
        {
            return Unauthorized();
        }

        try
        {
            var result = await reportCommentService.ReportAsync(
                commentId,
                userId.Value,
                request.Reason,
                request.Description ?? string.Empty,
                cancellationToken);
            if (result.NotFound)
            {
                return NotFound();
            }

            return result.Success
                ? Ok(new { message = "Comment reported successfully" })
                : BadRequest(new { message = "Unable to report comment" });
        }
        catch (UnauthorizedAccessException ex)
        {
            return StatusCode(StatusCodes.Status403Forbidden, ex.Message);
        }
        catch (ArgumentException ex)
        {
            return BadRequest(ex.Message);
        }
    }
}
