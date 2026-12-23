using System.Collections.Concurrent;

namespace PolyBucket.Api.Features.Mcp.RateLimiting;

public class ApiKeyRateLimitService(TimeProvider timeProvider) : IApiKeyRateLimitService
{
    private readonly ConcurrentDictionary<string, int> _hourCounts = new();
    private readonly ConcurrentDictionary<string, int> _dayCounts = new();

    public RateLimitCheckResult Check(Guid apiKeyId, int rateLimitPerHour, int rateLimitPerDay)
    {
        if (rateLimitPerHour <= 0 && rateLimitPerDay <= 0)
        {
            return new RateLimitCheckResult(true, null);
        }

        var now = timeProvider.GetUtcNow().UtcDateTime;
        EvictStaleCounters(now);

        var hourKey = $"{apiKeyId:N}:{now:yyyyMMddHH}";
        var dayKey = $"{apiKeyId:N}:{now:yyyyMMdd}";

        if (rateLimitPerDay > 0
            && _dayCounts.TryGetValue(dayKey, out var existingDayCount)
            && existingDayCount >= rateLimitPerDay)
        {
            var retryAfter = now.Date.AddDays(1) - now;
            return new RateLimitCheckResult(false, retryAfter);
        }

        var hourIncremented = false;
        if (rateLimitPerHour > 0)
        {
            var hourCount = _hourCounts.AddOrUpdate(hourKey, 1, (_, current) => current + 1);
            hourIncremented = true;
            if (hourCount > rateLimitPerHour)
            {
                _hourCounts.AddOrUpdate(hourKey, 0, (_, current) => Math.Max(0, current - 1));
                var hourStart = new DateTime(now.Year, now.Month, now.Day, now.Hour, 0, 0, DateTimeKind.Utc);
                var retryAfter = hourStart.AddHours(1) - now;
                return new RateLimitCheckResult(false, retryAfter);
            }
        }

        if (rateLimitPerDay > 0)
        {
            var dayCount = _dayCounts.AddOrUpdate(dayKey, 1, (_, current) => current + 1);
            if (dayCount > rateLimitPerDay)
            {
                if (hourIncremented)
                {
                    _hourCounts.AddOrUpdate(hourKey, 0, (_, current) => Math.Max(0, current - 1));
                }

                _dayCounts.AddOrUpdate(dayKey, 0, (_, current) => Math.Max(0, current - 1));
                var retryAfter = now.Date.AddDays(1) - now;
                return new RateLimitCheckResult(false, retryAfter);
            }
        }

        return new RateLimitCheckResult(true, null);
    }

    private void EvictStaleCounters(DateTime nowUtc)
    {
        var currentHourStamp = nowUtc.ToString("yyyyMMddHH");
        var currentDayStamp = nowUtc.ToString("yyyyMMdd");

        foreach (var key in _hourCounts.Keys)
        {
            var separator = key.LastIndexOf(':');
            if (separator < 0 || separator >= key.Length - 1)
            {
                _hourCounts.TryRemove(key, out _);
                continue;
            }

            var stamp = key[(separator + 1)..];
            if (string.CompareOrdinal(stamp, currentHourStamp) < 0)
            {
                _hourCounts.TryRemove(key, out _);
            }
        }

        foreach (var key in _dayCounts.Keys)
        {
            var separator = key.LastIndexOf(':');
            if (separator < 0 || separator >= key.Length - 1)
            {
                _dayCounts.TryRemove(key, out _);
                continue;
            }

            var stamp = key[(separator + 1)..];
            if (string.CompareOrdinal(stamp, currentDayStamp) < 0)
            {
                _dayCounts.TryRemove(key, out _);
            }
        }
    }
}