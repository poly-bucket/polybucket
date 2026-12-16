using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Hosting;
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
        var (service, _, lifetime) = CreateService(configured: false);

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
        var (service, _, lifetime) = CreateService(configured: true);

        // Act
        var result = await service.ApplyStorageSetupAsync(new ApplyStorageSetupCommand(), CancellationToken.None);
        await Task.Delay(TimeSpan.FromMilliseconds(1200));

        // Assert
        result.Success.ShouldBeTrue();
        result.RestartScheduled.ShouldBeTrue();
        lifetime.Verify(item => item.StopApplication(), Times.Once);
    }

    private static (ApplyStorageSetupService Service, PolyBucketDbContext Context, Mock<IHostApplicationLifetime> Lifetime) CreateService(bool configured)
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
        var service = new ApplyStorageSetupService(
            new ApplyStorageSetupRepository(context),
            lifetime.Object,
            NullLogger<ApplyStorageSetupService>.Instance);
        return (service, context, lifetime);
    }
}
