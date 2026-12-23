using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;

using PolyBucket.Api.Features.Comments.Domain;
using PolyBucket.Api.Features.Comments.GetComment.Repository;
using PolyBucket.Api.Features.Comments.GetCommentsForTarget.Domain;
using PolyBucket.Api.Features.Comments.Plugins;
using PolyBucket.Database.Entities.Comments;

namespace PolyBucket.Api.Features.Comments.GetComment.Domain;

public interface IGetCommentService
{
    Task<GetCommentResult> GetAsync(Guid commentId, Guid? currentUserId, CancellationToken cancellationToken = default);
}

public sealed record GetCommentResult(CommentResponse? Comment, bool NotFound);

public class GetCommentService(
    IGetCommentRepository repository,
    ICommentResponseMapper mapper,
    ICommentPermissionEvaluator permissions,
    ICommentTargetAccessEvaluator targetAccess) : IGetCommentService
{
    public async Task<GetCommentResult> GetAsync(Guid commentId, Guid? currentUserId, CancellationToken cancellationToken = default)
    {
        var comment = await repository.GetCommentByIdAsync(commentId, cancellationToken);
        var canModerate = await permissions.CanModerateCommentsAsync(currentUserId, cancellationToken);
        if (comment == null || (comment.IsHidden && !canModerate))
        {
            return new GetCommentResult(null, true);
        }

        if (!await targetAccess.CanAccessCommentAsync(commentId, currentUserId, cancellationToken))
        {
            return new GetCommentResult(null, true);
        }

        var canEditAny = await permissions.CanEditAnyCommentAsync(currentUserId, cancellationToken);
        var canDeleteAny = await permissions.CanDeleteAnyCommentAsync(currentUserId, cancellationToken);
        var mapped = await mapper.MapAsync(new[] { comment }, currentUserId, canDeleteAny, canEditAny, includeReplies: true, cancellationToken);
        return new GetCommentResult(mapped[0], false);
    }
}