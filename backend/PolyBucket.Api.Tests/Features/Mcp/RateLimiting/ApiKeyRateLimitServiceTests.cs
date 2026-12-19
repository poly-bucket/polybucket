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
        var service = new ApiKeyRateLimitService();
        var keyId = Guid.NewGuid();

        // Act
        var result = service.Check(keyId, rateLimitPerHour: 2, rateLimitPerDay: 0);

        // Assert
        result.IsAllowed.ShouldBeTrue();
    }

    [Fact(DisplayName = "Check blocks requests above the hourly limit.")]
    public void Check_OverHourlyLimit_Blocks()
    {
        // Arrange
        var service = new ApiKeyRateLimitService();
        var keyId = Guid.NewGuid();

        // Act
        service.Check(keyId, 1, 0);
        var second = service.Check(keyId, 1, 0);

        // Assert
        second.IsAllowed.ShouldBeFalse();
        second.RetryAfter.ShouldNotBeNull();
    }
}