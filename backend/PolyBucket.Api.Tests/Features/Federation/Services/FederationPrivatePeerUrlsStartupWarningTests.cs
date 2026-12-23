using Microsoft.Extensions.Logging;
using PolyBucket.Api.Features.Federation.Services;
using Shouldly;
using Xunit;

namespace PolyBucket.Api.Tests.Features.Federation.Services;

public class FederationPrivatePeerUrlsStartupWarningTests
{
    [Fact(DisplayName = "StartAsync logs a warning when private peer URLs are allowed.")]
    public async Task StartAsync_AllowPrivateHosts_LogsWarning()
    {
        // Arrange
        var logger = new CollectingLogger();
        var service = new FederationPrivatePeerUrlsStartupWarning(
            new FederationRemoteUrlPolicy(allowPrivateHosts: true),
            logger);

        // Act
        await service.StartAsync(CancellationToken.None);

        // Assert
        logger.WarningMessages.Count.ShouldBe(1);
        logger.WarningMessages[0].ShouldContain("AllowPrivatePeerUrls");
        logger.WarningMessages[0].ShouldContain("HTTPS");
    }

    [Fact(DisplayName = "StartAsync does not log when private peer URLs are disabled.")]
    public async Task StartAsync_PrivateHostsDisabled_LogsNothing()
    {
        // Arrange
        var logger = new CollectingLogger();
        var service = new FederationPrivatePeerUrlsStartupWarning(
            new FederationRemoteUrlPolicy(allowPrivateHosts: false),
            logger);

        // Act
        await service.StartAsync(CancellationToken.None);

        // Assert
        logger.WarningMessages.ShouldBeEmpty();
    }

    private sealed class CollectingLogger : ILogger<FederationPrivatePeerUrlsStartupWarning>
    {
        public List<string> WarningMessages { get; } = [];

        public IDisposable? BeginScope<TState>(TState state) where TState : notnull => null;

        public bool IsEnabled(LogLevel logLevel) => true;

        public void Log<TState>(
            LogLevel logLevel,
            EventId eventId,
            TState state,
            Exception? exception,
            Func<TState, Exception?, string> formatter)
        {
            if (logLevel == LogLevel.Warning)
            {
                WarningMessages.Add(formatter(state, exception));
            }
        }
    }
}