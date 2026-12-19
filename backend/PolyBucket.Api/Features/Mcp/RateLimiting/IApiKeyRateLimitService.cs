namespace PolyBucket.Api.Features.Mcp.RateLimiting;

public interface IApiKeyRateLimitService
{
    RateLimitCheckResult Check(Guid apiKeyId, int rateLimitPerHour, int rateLimitPerDay);
}

public sealed record RateLimitCheckResult(bool IsAllowed, TimeSpan? RetryAfter);