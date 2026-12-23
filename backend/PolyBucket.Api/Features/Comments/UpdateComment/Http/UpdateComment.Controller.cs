using System.Threading;
using System.Threading.Tasks;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using PolyBucket.Api.Features.Authentication.Authorization;
using PolyBucket.Api.Features.Comments.Http;
using PolyBucket.Api.Features.Comments.Plugins;
using PolyBucket.Api.Features.Comments.UpdateComment.Domain;

namespace PolyBucket.Api.Features.Comments.UpdateComment.Http;

[ApiController]
[Route("api/comments")]
[Authorize]
[ServiceFilter(typeof(RequireCommentsWriteAccessFilter))]
public class UpdateCommentController(IUpdateCommentService updateCommentService) : ControllerBase
{
    /// <summary>
    /// Edits a comment when the caller is the author or holds edit-any permission.
    /// </summary>
    /// <param name="commentId">The comment id.</param>
    /// <param name="request">The new content.</param>
    /// <param name="cancellationToken">Cancellation token.</param>
    /// <response code="200">The updated comment.</response>
    /// <response code="400">The comment could not be updated.</response>
    /// <response code="401">The caller is not signed in.</response>
    /// <response code="403">The caller cannot edit the comment, or their email must be verified first.</response>
    /// <response code="404">The comment does not exist or the caller cannot view its target.</response>
    [HttpPut("{commentId:guid}")]
    [RequireVerifiedEmail]
    [ProducesResponseType(typeof(CommentResponse), StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status400BadRequest)]
    [ProducesResponseType(StatusCodes.Status401Unauthorized)]
    [ProducesResponseType(StatusCodes.Status403Forbidden)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    public async Task<IActionResult> UpdateComment(Guid commentId, [FromBody] UpdateCommentContentRequest request, CancellationToken cancellationToken)
    {
        var userId = User.GetCommentUserId();
        if (userId == null)
        {
            return Unauthorized();
        }

        var result = await updateCommentService.UpdateAsync(commentId, userId.Value, request.Content, User.IsCommentAdmin(), cancellationToken);
        if (result.NotFound)
        {
            return NotFound();
        }

        if (result.Forbidden)
        {
            return Forbid();
        }

        return result.ErrorMessage == null
            ? Ok(result.Comment)
            : BadRequest(new { message = result.ErrorMessage });
    }
}
