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
        var hourKey = $"{apiKeyId:N}:{now:yyyyMMddHH}";
        var dayKey = $"{apiKeyId:N}:{now:yyyyMMdd}";

        if (rateLimitPerHour > 0)
        {
            var hourCount = _hourCounts.AddOrUpdate(hourKey, 1, (_, current) => current + 1);
            if (hourCount > rateLimitPerHour)
            {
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
                var retryAfter = now.Date.AddDays(1) - now;
                return new RateLimitCheckResult(false, retryAfter);
            }
        }

        return new RateLimitCheckResult(true, null);
    }
}