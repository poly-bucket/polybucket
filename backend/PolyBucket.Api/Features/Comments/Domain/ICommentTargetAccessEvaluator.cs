using PolyBucket.Database.Entities.Comments;

namespace PolyBucket.Api.Features.Comments.Domain;

public interface ICommentTargetAccessEvaluator
{
    Task<bool> CanAccessTargetAsync(CommentTarget target, Guid? callerUserId, CancellationToken cancellationToken = default);

    Task<bool> CanAccessCommentAsync(Guid commentId, Guid? callerUserId, CancellationToken cancellationToken = default);
}