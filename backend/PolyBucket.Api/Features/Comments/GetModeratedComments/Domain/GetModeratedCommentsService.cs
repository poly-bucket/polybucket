using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;

using PolyBucket.Api.Features.Comments.Domain;
using PolyBucket.Api.Features.Comments.GetCommentsForTarget.Domain;
using PolyBucket.Api.Features.Comments.GetModeratedComments.Repository;
using PolyBucket.Api.Features.Comments.Plugins;
using PolyBucket.Database.Entities.Comments;

namespace PolyBucket.Api.Features.Comments.GetModeratedComments.Domain;

public interface IGetModeratedCommentsService
{
    Task<GetModeratedCommentsResult> GetAsync(int page, int pageSize, Guid? currentUserId, CancellationToken cancellationToken = default);
}

public sealed record GetModeratedCommentsResult(IReadOnlyList<CommentResponse>? Comments, string? ErrorMessage);

public class GetModeratedCommentsService(
    IGetModeratedCommentsRepository repository,
    ICommentResponseMapper mapper,
    ICommentPermissionEvaluator permissions) : IGetModeratedCommentsService
{
    public async Task<GetModeratedCommentsResult> GetAsync(int page, int pageSize, Guid? currentUserId, CancellationToken cancellationToken = default)
    {
        if (page < 1 || pageSize < 1 || pageSize > CommentLimits.MaxPageSize)
        {
            return new GetModeratedCommentsResult(null, $"Page must be at least 1 and page size between 1 and {CommentLimits.MaxPageSize}");
        }

        var comments = (await repository.GetModeratedCommentsAsync(page, pageSize, cancellationToken)).ToList();
        var canEditAny = await permissions.CanEditAnyCommentAsync(currentUserId, cancellationToken);
        var canDeleteAny = await permissions.CanDeleteAnyCommentAsync(currentUserId, cancellationToken);
        var mapped = await mapper.MapAsync(comments, currentUserId, canDeleteAny, canEditAny, includeReplies: false, cancellationToken);
        return new GetModeratedCommentsResult(mapped, null);
    }
}