using System;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;
using PolyBucket.Api.Features.Users.Domain;
using PolyBucket.Api.Features.Users.GetLikeHistory.Repository;

namespace PolyBucket.Api.Features.Users.GetLikeHistory.Domain;

public class GetLikeHistoryService(
    IGetLikeHistoryRepository repository,
    TimeProvider timeProvider) : IGetLikeHistoryService
{
    public async Task<(GetLikeHistoryOutcome Outcome, GetLikeHistoryResult? Result)> GetHistoryAsync(
        GetLikeHistoryQuery query,
        CancellationToken cancellationToken = default)
    {
        if (!DailyCountSeriesCalculator.IsAllowedDayWindow(query.Days))
        {
            return (GetLikeHistoryOutcome.InvalidDays, null);
        }

        var userExists = await repository.UserExistsAsync(query.UserId, cancellationToken);

        if (!userExists)
        {
            return (GetLikeHistoryOutcome.UserNotFound, null);
        }

        if (query.RequestingUserId != query.UserId)
        {
            return (GetLikeHistoryOutcome.Forbidden, null);
        }

        var (windowStart, windowEndExclusive) =
            DailyCountSeriesCalculator.GetWindow(timeProvider.GetUtcNow().UtcDateTime, query.Days);

        var spans = await repository.GetLikeSpansAsync(query.UserId, cancellationToken);
        var series = DailyCountSeriesCalculator.Build(spans, windowStart, windowEndExclusive);

        var result = new GetLikeHistoryResult
        {
            Days = query.Days,
            Points = series.Select(p => new LikeHistoryPointDto
            {
                Date = p.DateUtc,
                LikeCount = p.Count
            }).ToList()
        };

        return (GetLikeHistoryOutcome.Success, result);
    }
}
