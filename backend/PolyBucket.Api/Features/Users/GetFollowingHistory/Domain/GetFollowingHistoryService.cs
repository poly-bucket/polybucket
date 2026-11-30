using System;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;
using PolyBucket.Api.Features.Users.Domain;
using PolyBucket.Api.Features.Users.GetFollowingHistory.Repository;

namespace PolyBucket.Api.Features.Users.GetFollowingHistory.Domain;

public class GetFollowingHistoryService(
    IGetFollowingHistoryRepository repository,
    TimeProvider timeProvider) : IGetFollowingHistoryService
{
    public async Task<(GetFollowingHistoryOutcome Outcome, GetFollowingHistoryResult? Result)> GetHistoryAsync(
        GetFollowingHistoryQuery query,
        CancellationToken cancellationToken = default)
    {
        if (!DailyCountSeriesCalculator.IsAllowedDayWindow(query.Days))
        {
            return (GetFollowingHistoryOutcome.InvalidDays, null);
        }

        var userExists = await repository.UserExistsAsync(query.UserId, cancellationToken);

        if (!userExists)
        {
            return (GetFollowingHistoryOutcome.UserNotFound, null);
        }

        if (query.RequestingUserId != query.UserId)
        {
            return (GetFollowingHistoryOutcome.Forbidden, null);
        }

        var (windowStart, windowEndExclusive) =
            DailyCountSeriesCalculator.GetWindow(timeProvider.GetUtcNow().UtcDateTime, query.Days);

        var spans = await repository.GetFollowingSpansAsync(query.UserId, cancellationToken);
        var series = DailyCountSeriesCalculator.Build(spans, windowStart, windowEndExclusive);

        var result = new GetFollowingHistoryResult
        {
            Days = query.Days,
            Points = series.Select(p => new FollowingHistoryPointDto
            {
                Date = p.DateUtc,
                FollowingCount = p.Count
            }).ToList()
        };

        return (GetFollowingHistoryOutcome.Success, result);
    }
}
