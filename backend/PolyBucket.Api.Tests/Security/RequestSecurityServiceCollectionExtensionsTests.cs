using Microsoft.Extensions.FileProviders;
using Microsoft.Extensions.Hosting;
using PolyBucket.Api.Extensions;
using PolyBucket.Api.Settings;
using Shouldly;
using Xunit;

namespace PolyBucket.Api.Tests.Security;

public class RequestSecurityServiceCollectionExtensionsTests
{
    [Fact(DisplayName = "When POLYBUCKET_TEST_HOST is set in Production, rate limiting remains enabled.")]
    public void ResolveRateLimitingEnabled_TestHostInProduction_StaysEnabled()
    {
        // Arrange
        var settings = new RateLimitingSettings { Enabled = true };
        var environment = new StubHostEnvironment(Environments.Production);

        // Act
        var enabled = RequestSecurityServiceCollectionExtensions.ResolveRateLimitingEnabled(
            settings,
            isTestHost: true,
            isForcedRateLimit: false,
            environment);

        // Assert
        enabled.ShouldBeTrue();
    }

    [Fact(DisplayName = "When POLYBUCKET_TEST_HOST is set in Test without force flag, rate limiting is disabled.")]
    public void ResolveRateLimitingEnabled_TestHostInTest_DisablesRateLimiting()
    {
        // Arrange
        var settings = new RateLimitingSettings { Enabled = true };
        var environment = new StubHostEnvironment("Test");

        // Act
        var enabled = RequestSecurityServiceCollectionExtensions.ResolveRateLimitingEnabled(
            settings,
            isTestHost: true,
            isForcedRateLimit: false,
            environment);

        // Assert
        enabled.ShouldBeFalse();
    }

    [Fact(DisplayName = "When POLYBUCKET_FORCE_RATE_LIMIT is set alongside POLYBUCKET_TEST_HOST, rate limiting stays enabled.")]
    public void ResolveRateLimitingEnabled_TestHostWithForceFlag_StaysEnabled()
    {
        // Arrange
        var settings = new RateLimitingSettings { Enabled = true };
        var environment = new StubHostEnvironment("Test");

        // Act
        var enabled = RequestSecurityServiceCollectionExtensions.ResolveRateLimitingEnabled(
            settings,
            isTestHost: true,
            isForcedRateLimit: true,
            environment);

        // Assert
        enabled.ShouldBeTrue();
    }

    [Fact(DisplayName = "When RateLimiting:Enabled is false in config, rate limiting stays disabled.")]
    public void ResolveRateLimitingEnabled_ConfigDisabled_ReturnsFalse()
    {
        // Arrange
        var settings = new RateLimitingSettings { Enabled = false };
        var environment = new StubHostEnvironment(Environments.Production);

        // Act
        var enabled = RequestSecurityServiceCollectionExtensions.ResolveRateLimitingEnabled(
            settings,
            isTestHost: false,
            isForcedRateLimit: false,
            environment);

        // Assert
        enabled.ShouldBeFalse();
    }

    private sealed class StubHostEnvironment(string environmentName) : IHostEnvironment
    {
        public string EnvironmentName { get; set; } = environmentName;
        public string ApplicationName { get; set; } = "PolyBucket.Api";
        public string ContentRootPath { get; set; } = string.Empty;
        public IFileProvider ContentRootFileProvider { get; set; } = new NullFileProvider();
    }
}
