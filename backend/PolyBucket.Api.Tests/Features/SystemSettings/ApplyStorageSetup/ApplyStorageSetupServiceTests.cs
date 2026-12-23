using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Logging.Abstractions;
using Moq;
using PolyBucket.Api.Features.SystemSettings.ApplyStorageSetup.Domain;
using PolyBucket.Api.Features.SystemSettings.ApplyStorageSetup.Repository;
using Shouldly;

namespace PolyBucket.Api.Tests.Features.SystemSettings.ApplyStorageSetup;

public class ApplyStorageSetupServiceTests
{
    [Fact(DisplayName = "When storage is not configured, apply storage setup does not schedule a restart.")]
    public async Task ApplyStorageSetup_NotConfigured_ReturnsFailure()
    {
        // Arrange
        var (service, _, lifetime, _) = CreateService(configured: false);

        // Act
        var result = await service.ApplyStorageSetupAsync(new ApplyStorageSetupCommand(), CancellationToken.None);

        // Assert
        result.Success.ShouldBeFalse();
        result.RestartScheduled.ShouldBeFalse();
        lifetime.Verify(item => item.StopApplication(), Times.Never);
    }

    [Fact(DisplayName = "When storage is configured, apply storage setup schedules a restart.")]
    public async Task ApplyStorageSetup_Configured_SchedulesRestart()
    {
        // Arrange
        var (service, _, lifetime, _) = CreateService(configured: true);

        // Act
        var result = await service.ApplyStorageSetupAsync(new ApplyStorageSetupCommand(), CancellationToken.None);
        await Task.Delay(TimeSpan.FromMilliseconds(1200));

        // Assert
        result.Success.ShouldBeTrue();
        result.RestartScheduled.ShouldBeTrue();
        lifetime.Verify(item => item.StopApplication(), Times.Once);
    }

    [Fact(DisplayName = "When storage is configured, apply storage setup logs the triggering user id.")]
    public async Task ApplyStorageSetup_Configured_LogsTriggeredByUserId()
    {
        // Arrange
        var userId = Guid.NewGuid();
        var (service, _, lifetime, logger) = CreateService(configured: true);
        lifetime.SetupGet(item => item.ApplicationStopping).Returns(new CancellationToken(true));

        // Act
        await service.ApplyStorageSetupAsync(new ApplyStorageSetupCommand { TriggeredByUserId = userId }, CancellationToken.None);

        // Assert
        logger.Verify(
            x => x.Log(
                LogLevel.Warning,
                It.IsAny<EventId>(),
                It.Is<It.IsAnyType>((state, _) => state.ToString()!.Contains(userId.ToString(), StringComparison.Ordinal)),
                It.IsAny<Exception>(),
                It.IsAny<Func<It.IsAnyType, Exception?, string>>()),
            Times.Once);
    }

    private static (ApplyStorageSetupService Service, PolyBucketDbContext Context, Mock<IHostApplicationLifetime> Lifetime, Mock<ILogger<ApplyStorageSetupService>> Logger) CreateService(bool configured)
    {
        var options = new DbContextOptionsBuilder<PolyBucketDbContext>()
            .UseInMemoryDatabase(Guid.NewGuid().ToString())
            .Options;
        var context = new PolyBucketDbContext(options);
        context.SystemSetups.Add(new SystemSetup
        {
            Id = Guid.NewGuid(),
            IsStorageConfigured = configured,
            CreatedAt = DateTime.UtcNow,
            UpdatedAt = DateTime.UtcNow
        });
        context.SaveChanges();
        var lifetime = new Mock<IHostApplicationLifetime>();
        lifetime.SetupGet(item => item.ApplicationStopping).Returns(CancellationToken.None);
        var logger = new Mock<ILogger<ApplyStorageSetupService>>();
        var service = new ApplyStorageSetupService(
            new ApplyStorageSetupRepository(context),
            lifetime.Object,
            logger.Object);
        return (service, context, lifetime, logger);
    }
}
