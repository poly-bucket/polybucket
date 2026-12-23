using System;
using System.Threading;
using System.Threading.Tasks;

using PolyBucket.Api.Features.Comments.Domain;
using PolyBucket.Api.Features.Comments.GetCommentsForTarget.Domain;
using PolyBucket.Api.Features.Comments.Plugins;
using PolyBucket.Api.Features.Comments.UpdateComment.Repository;

namespace PolyBucket.Api.Features.Comments.UpdateComment.Domain;

public interface IUpdateCommentService
{
    Task<UpdateCommentResult> UpdateAsync(Guid commentId, Guid userId, string content, CancellationToken cancellationToken = default);
}

public sealed record UpdateCommentResult(CommentResponse? Comment, string? ErrorMessage, bool Forbidden, bool NotFound = false);

public class UpdateCommentService(
    IUpdateCommentRepository repository,
    ICommentResponseMapper mapper,
    ICommentPermissionEvaluator permissions,
    ICommentTargetAccessEvaluator targetAccess) : IUpdateCommentService
{
    public async Task<UpdateCommentResult> UpdateAsync(Guid commentId, Guid userId, string content, CancellationToken cancellationToken = default)
    {
        if (!await targetAccess.CanAccessCommentAsync(commentId, userId, cancellationToken))
        {
            return new UpdateCommentResult(null, null, false, NotFound: true);
        }

        try
        {
            var canEditAny = await permissions.CanEditAnyCommentAsync(userId, cancellationToken);
            var comment = await repository.UpdateCommentAsync(commentId, userId, content, canEditAny, cancellationToken);
            var canDeleteAny = await permissions.CanDeleteAnyCommentAsync(userId, cancellationToken);
            var mapped = await mapper.MapAsync(new[] { comment }, userId, canDeleteAny, canEditAny, includeReplies: true, cancellationToken);
            return new UpdateCommentResult(mapped[0], null, false);
        }
        catch (InvalidOperationException ex)
        {
            return new UpdateCommentResult(null, ex.Message, false);
        }
        catch (UnauthorizedAccessException)
        {
            return new UpdateCommentResult(null, null, true);
        }
    }
}