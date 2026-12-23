using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;

using PolyBucket.Api.Features.Comments.Domain;
using PolyBucket.Api.Features.Comments.GetCommentStatistics.Repository;
using PolyBucket.Api.Features.Comments.GetCommentsForTarget.Domain;
using PolyBucket.Api.Features.Comments.Plugins;
using PolyBucket.Database.Entities.Comments;

namespace PolyBucket.Api.Features.Comments.GetCommentStatistics.Domain;

public interface IGetCommentStatisticsService
{
    Task<GetCommentStatisticsResult> GetAsync(string targetType, Guid targetId, Guid? currentUserId, CancellationToken cancellationToken = default);
}

public sealed record GetCommentStatisticsResult(CommentStatistics? Statistics, string? ErrorMessage, bool NotFound = false);

public class GetCommentStatisticsService(
    IGetCommentStatisticsRepository repository,
    ICommentTargetAccessEvaluator targetAccess) : IGetCommentStatisticsService
{
    public async Task<GetCommentStatisticsResult> GetAsync(string targetType, Guid targetId, Guid? currentUserId, CancellationToken cancellationToken = default)
    {
        if (!CommentTargetParser.TryParse(targetType, targetId, out var target))
        {
            return new GetCommentStatisticsResult(null, $"Invalid target type: {targetType}");
        }

        if (!await targetAccess.CanAccessTargetAsync(target, currentUserId, cancellationToken))
        {
            return new GetCommentStatisticsResult(null, null, NotFound: true);
        }

        return new GetCommentStatisticsResult(await repository.GetCommentStatisticsAsync(target, cancellationToken), null);
    }
}
