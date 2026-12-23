using PolyBucket.Api.Features.Mcp.RateLimiting;
using Shouldly;
using Xunit;

namespace PolyBucket.Api.Tests.Features.Mcp.RateLimiting;

public class ApiKeyRateLimitServiceTests
{
    [Fact(DisplayName = "Check allows requests under the hourly limit.")]
    public void Check_UnderLimit_Allows()
    {
        // Arrange
        var service = new ApiKeyRateLimitService(TimeProvider.System);
        var keyId = Guid.NewGuid();

        // Act
        var result = service.Check(keyId, rateLimitPerHour: 2, rateLimitPerDay: 0);

        // Assert
        result.IsAllowed.ShouldBeTrue();
    }

    [Fact(DisplayName = "When the hourly limit is exceeded at 10:59:30 UTC, Retry-After is 30 seconds.")]
    public void Check_OverHourlyLimit_AtHourEnd_RetryAfterIsThirtySeconds()
    {
        // Arrange
        var utc = new DateTime(2026, 12, 23, 10, 59, 30, DateTimeKind.Utc);
        var clock = new FixedTimeProvider(utc);
        var service = new ApiKeyRateLimitService(clock);
        var keyId = Guid.NewGuid();

        // Act
        service.Check(keyId, 1, 0);
        var second = service.Check(keyId, 1, 0);

        // Assert
        second.IsAllowed.ShouldBeFalse();
        second.RetryAfter.ShouldNotBeNull();
        second.RetryAfter!.Value.ShouldBe(TimeSpan.FromSeconds(30));
    }

    [Fact(DisplayName = "When the hourly limit is exceeded at the start of the hour, Retry-After is one hour.")]
    public void Check_OverHourlyLimit_AtHourStart_RetryAfterIsOneHour()
    {
        // Arrange
        var utc = new DateTime(2026, 12, 23, 10, 0, 0, DateTimeKind.Utc);
        var clock = new FixedTimeProvider(utc);
        var service = new ApiKeyRateLimitService(clock);
        var keyId = Guid.NewGuid();

        // Act
        service.Check(keyId, 1, 0);
        var second = service.Check(keyId, 1, 0);

        // Assert
        second.IsAllowed.ShouldBeFalse();
        second.RetryAfter.ShouldNotBeNull();
        second.RetryAfter!.Value.ShouldBe(TimeSpan.FromHours(1));
    }

    [Fact(DisplayName = "When the hourly limit is exceeded at 10:15:00 UTC, Retry-After is 45 minutes.")]
    public void Check_OverHourlyLimit_MidHour_RetryAfterIsFortyFiveMinutes()
    {
        // Arrange
        var utc = new DateTime(2026, 12, 23, 10, 15, 0, DateTimeKind.Utc);
        var clock = new FixedTimeProvider(utc);
        var service = new ApiKeyRateLimitService(clock);
        var keyId = Guid.NewGuid();

        // Act
        service.Check(keyId, 1, 0);
        var second = service.Check(keyId, 1, 0);

        // Assert
        second.IsAllowed.ShouldBeFalse();
        second.RetryAfter.ShouldNotBeNull();
        second.RetryAfter!.Value.ShouldBe(TimeSpan.FromMinutes(45));
    }

    [Fact(DisplayName = "When the daily limit rejects, the hourly counter is unchanged.")]
    public void Check_DailyReject_DoesNotConsumeHourlyQuota()
    {
        // Arrange
        var utc = new DateTime(2026, 12, 23, 10, 0, 0, DateTimeKind.Utc);
        var clock = new FixedTimeProvider(utc);
        var service = new ApiKeyRateLimitService(clock);
        var keyId = Guid.NewGuid();

        // Act
        service.Check(keyId, rateLimitPerHour: 5, rateLimitPerDay: 1);
        var dailyReject = service.Check(keyId, rateLimitPerHour: 5, rateLimitPerDay: 1);
        var hourlyProbe = service.Check(keyId, rateLimitPerHour: 5, rateLimitPerDay: 0);

        // Assert
        dailyReject.IsAllowed.ShouldBeFalse();
        hourlyProbe.IsAllowed.ShouldBeTrue();
    }

    [Fact(DisplayName = "When the daily limit is exceeded at 10:00:00 UTC, Retry-After is 14 hours.")]
    public void Check_OverDailyLimit_RetryAfterIsUntilNextUtcDay()
    {
        // Arrange
        var utc = new DateTime(2026, 12, 23, 10, 0, 0, DateTimeKind.Utc);
        var clock = new FixedTimeProvider(utc);
        var service = new ApiKeyRateLimitService(clock);
        var keyId = Guid.NewGuid();

        // Act
        service.Check(keyId, 0, 1);
        var second = service.Check(keyId, 0, 1);

        // Assert
        second.IsAllowed.ShouldBeFalse();
        second.RetryAfter.ShouldNotBeNull();
        second.RetryAfter!.Value.ShouldBe(TimeSpan.FromHours(14));
    }

    private sealed class FixedTimeProvider(DateTime utcNow) : TimeProvider
    {
        public override DateTimeOffset GetUtcNow() => new(utcNow, TimeSpan.Zero);
    }
}