using System;
using System.Collections.Generic;
using System.Linq;

namespace PolyBucket.Api.Features.Users.Domain;

public sealed class DailyCountPoint
{
    public DateTime DateUtc { get; init; }
    public int Count { get; init; }
}

public static class DailyCountSeriesCalculator
{
    public static readonly IReadOnlyList<int> AllowedDayWindows = [7, 30, 90];

    public static bool IsAllowedDayWindow(int days) => AllowedDayWindows.Contains(days);

    public static (DateTime WindowStartUtc, DateTime WindowEndUtcExclusive) GetWindow(DateTime nowUtc, int days)
    {
        var today = nowUtc.Date;
        return (today.AddDays(-(days - 1)), today.AddDays(1));
    }

    public static IReadOnlyList<DailyCountPoint> Build(
        IReadOnlyList<(DateTime CreatedAt, DateTime? DeletedAt)> spans,
        DateTime windowStartUtc,
        DateTime windowEndUtcExclusive)
    {
        var points = new List<DailyCountPoint>();
        for (var day = windowStartUtc.Date; day < windowEndUtcExclusive.Date; day = day.AddDays(1))
        {
            var dayEnd = day.AddDays(1);
            var count = spans.Count(s =>
                s.CreatedAt < dayEnd && (s.DeletedAt == null || s.DeletedAt >= dayEnd));
            points.Add(new DailyCountPoint { DateUtc = day, Count = count });
        }

        return points;
    }
}
