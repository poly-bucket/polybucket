using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;

using PolyBucket.Api.Features.Comments.DeleteComment.Repository;
using PolyBucket.Api.Features.Comments.Domain;

namespace PolyBucket.Api.Features.Comments.DeleteComment.Domain;

public interface IDeleteCommentService
{
    Task<bool> DeleteAsync(Guid commentId, Guid userId, CancellationToken cancellationToken = default);
}

public class DeleteCommentService(
    IDeleteCommentRepository repository,
    ICommentTargetAccessEvaluator targetAccess,
    ICommentPermissionEvaluator permissions) : IDeleteCommentService
{
    public async Task<bool> DeleteAsync(Guid commentId, Guid userId, CancellationToken cancellationToken = default)
    {
        if (!await targetAccess.CanAccessCommentAsync(commentId, userId, cancellationToken))
        {
            return false;
        }

        var canDeleteAny = await permissions.CanDeleteAnyCommentAsync(userId, cancellationToken);
        return await repository.DeleteCommentAsync(commentId, userId, canDeleteAny, cancellationToken);
    }
}
