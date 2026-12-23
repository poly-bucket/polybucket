using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;

using PolyBucket.Api.Features.Comments.Domain;
using PolyBucket.Api.Features.Comments.GetCommentsForTarget.Repository;
using PolyBucket.Api.Features.Comments.Plugins;
using PolyBucket.Database.Entities.Comments;

namespace PolyBucket.Api.Features.Comments.GetCommentsForTarget.Domain;

public interface IGetCommentsForTargetService
{
    Task<GetCommentsForTargetResult> GetAsync(string targetType, Guid targetId, int page, int pageSize, bool includeHidden, Guid? currentUserId, CancellationToken cancellationToken = default);
}

public sealed record GetCommentsForTargetResult(CommentsPagedResponse? Page, string? ErrorMessage, bool NotFound = false);

public class GetCommentsForTargetService(
    IGetCommentsForTargetRepository repository,
    ICommentResponseMapper mapper,
    ICommentPermissionEvaluator permissions,
    ICommentTargetAccessEvaluator targetAccess) : IGetCommentsForTargetService
{
    public async Task<GetCommentsForTargetResult> GetAsync(string targetType, Guid targetId, int page, int pageSize, bool includeHidden, Guid? currentUserId, CancellationToken cancellationToken = default)
    {
        if (!CommentTargetParser.TryParse(targetType, targetId, out var target))
        {
            return new GetCommentsForTargetResult(null, $"Invalid target type: {targetType}");
        }

        if (page < 1 || pageSize < 1 || pageSize > CommentLimits.MaxPageSize)
        {
            return new GetCommentsForTargetResult(null, $"Page must be at least 1 and page size between 1 and {CommentLimits.MaxPageSize}");
        }

        if (!await targetAccess.CanAccessTargetAsync(target, currentUserId, cancellationToken))
        {
            return new GetCommentsForTargetResult(null, null, NotFound: true);
        }

        var canModerate = await permissions.CanModerateCommentsAsync(currentUserId, cancellationToken);
        var showHidden = includeHidden && canModerate;
        var comments = (await repository.GetCommentsForTargetAsync(target, showHidden, page, pageSize, cancellationToken)).ToList();
        var totalCount = await repository.GetCommentCountForTargetAsync(target, showHidden, cancellationToken);
        var statistics = await repository.GetCommentStatisticsAsync(target, cancellationToken);
        var canEditAny = await permissions.CanEditAnyCommentAsync(currentUserId, cancellationToken);
        var canDeleteAny = await permissions.CanDeleteAnyCommentAsync(currentUserId, cancellationToken);
        var mapped = await mapper.MapAsync(comments, currentUserId, canDeleteAny, canEditAny, includeReplies: true, cancellationToken);

        return new GetCommentsForTargetResult(new CommentsPagedResponse
        {
            Comments = mapped,
            TotalCount = totalCount,
            Page = page,
            PageSize = pageSize,
            TotalPages = (int)Math.Ceiling((double)totalCount / pageSize),
            Statistics = statistics
        }, null);
    }
}