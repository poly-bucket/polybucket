using System;
using System.Collections.Generic;
using System.Linq;
using PolyBucket.Api.Features.Users.Domain;
using PolyBucket.Api.Features.Users.Follow.Repository;

namespace PolyBucket.Api.Features.Users.Follow.Domain;

public static class FollowerHistoryCalculator
{
    public static IReadOnlyList<FollowerHistoryRow> BuildSeries(
        IReadOnlyList<(DateTime CreatedAt, DateTime? DeletedAt)> follows,
        DateTime windowStartUtc,
        DateTime windowEndUtcExclusive)
    {
        return DailyCountSeriesCalculator
            .Build(follows, windowStartUtc, windowEndUtcExclusive)
            .Select(p => new FollowerHistoryRow { DateUtc = p.DateUtc, FollowerCount = p.Count })
            .ToList();
    }
}
