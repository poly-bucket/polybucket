namespace PolyBucket.Api.Features.Comments.Domain;

public interface ICommentTargetAccessRepository
{
    Task<CommentTargetModelSnapshot?> GetModelAsync(Guid modelId, CancellationToken cancellationToken = default);

    Task<CommentTargetCollectionSnapshot?> GetCollectionAsync(Guid collectionId, CancellationToken cancellationToken = default);

    Task<CommentTargetUserSnapshot?> GetUserAsync(Guid userId, CancellationToken cancellationToken = default);

    Task<CommentTargetCommentSnapshot?> GetCommentTargetAsync(Guid commentId, CancellationToken cancellationToken = default);
}