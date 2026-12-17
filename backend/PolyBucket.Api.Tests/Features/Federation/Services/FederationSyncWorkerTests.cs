using System;
using System.Collections.Generic;
using System.Threading;
using System.Threading.Tasks;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging;
using Moq;
using PolyBucket.Api.Features.Federation.Services;
using PolyBucket.Api.Features.Federation.SyncFederatedInstance.Domain;
using PolyBucket.Api.Features.Federation.SyncFederatedInstance.Http;
using PolyBucket.Api.Features.SystemSettings.Services;
using PolyBucket.Database.Entities.Federation;
using PolyBucket.Database.Persistence;
using Shouldly;
using Xunit;

namespace PolyBucket.Api.Tests.Features.Federation.Services;

public class FederationSyncWorkerTests
{
    [Fact(DisplayName = "Worker runs only due Automatic active instances and isolates per-peer failures.")]
    public async Task RunDueSyncsOnce_DueAutomaticPeers_RunsEligibleAndIsolatesErrors()
    {
        // Arrange
        var dbName = Guid.NewGuid().ToString();
        var options = new DbContextOptionsBuilder<PolyBucketDbContext>()
            .UseInMemoryDatabase(dbName)
            .Options;

        var failingDueId = Guid.NewGuid();
        var succeedingDueId = Guid.NewGuid();
        var futureDueId = Guid.NewGuid();
        var manualId = Guid.NewGuid();

        using (var seedContext = new PolyBucketDbContext(options))
        {
            seedContext.FederationSettings.Add(new FederationSettings
            {
                Id = Guid.NewGuid(),
                DefaultSyncIntervalMinutes = 45
            });
            seedContext.FederatedInstances.AddRange(
                new FederatedInstance
                {
                    Id = failingDueId,
                    Name = "Failing Peer",
                    BaseUrl = "https://fail.example.com",
                    Status = FederationStatus.Active,
                    IsEnabled = true,
                    TheirToken = "enc-1",
                    SyncMode = SyncMode.Automatic,
                    SyncInterval = null,
                    NextSyncAt = DateTime.UtcNow.AddMinutes(-5)
                },
                new FederatedInstance
                {
                    Id = succeedingDueId,
                    Name = "Good Peer",
                    BaseUrl = "https://good.example.com",
                    Status = FederationStatus.Active,
                    IsEnabled = true,
                    TheirToken = "enc-2",
                    SyncMode = SyncMode.Automatic,
                    SyncInterval = SyncInterval.Daily,
                    NextSyncAt = null
                },
                new FederatedInstance
                {
                    Id = futureDueId,
                    Name = "Not Due Peer",
                    BaseUrl = "https://future.example.com",
                    Status = FederationStatus.Active,
                    IsEnabled = true,
                    TheirToken = "enc-3",
                    SyncMode = SyncMode.Automatic,
                    NextSyncAt = DateTime.UtcNow.AddHours(3)
                },
                new FederatedInstance
                {
                    Id = manualId,
                    Name = "Manual Peer",
                    BaseUrl = "https://manual.example.com",
                    Status = FederationStatus.Active,
                    IsEnabled = true,
                    TheirToken = "enc-4",
                    SyncMode = SyncMode.Manual
                });
            await seedContext.SaveChangesAsync();
        }

        var syncedIds = new List<Guid>();
        var syncService = new Mock<IFederationCatalogSyncService>();
        syncService.Setup(s => s.SyncInstanceAsync(failingDueId, Guid.Empty, It.IsAny<CancellationToken>()))
            .ThrowsAsync(new InvalidOperationException("Peer down"));
        syncService.Setup(s => s.SyncInstanceAsync(succeedingDueId, Guid.Empty, It.IsAny<CancellationToken>()))
            .Callback<Guid, Guid, CancellationToken>((id, _, _) => syncedIds.Add(id))
            .ReturnsAsync(new OkObjectResult(new SyncFederatedInstanceResponse { InstanceId = succeedingDueId }));

        var policy = new Mock<ISiteFederationPolicy>();
        policy.Setup(p => p.GetSnapshotAsync(It.IsAny<CancellationToken>()))
            .ReturnsAsync(new SiteFederationPolicySnapshot(Guid.NewGuid(), true, "Local", "", "", "code"));

        var renewalService = new Mock<IFederationTokenRenewalService>();
        var services = new ServiceCollection();
        services.AddScoped(_ => new PolyBucketDbContext(options));
        services.AddScoped(_ => syncService.Object);
        services.AddScoped(_ => policy.Object);
        services.AddScoped(_ => renewalService.Object);
        using var provider = services.BuildServiceProvider();

        var worker = new FederationSyncWorker(
            provider.GetRequiredService<IServiceScopeFactory>(),
            new Mock<ILogger<FederationSyncWorker>>().Object);

        // Act
        var completed = await worker.RunDueSyncsOnceAsync();

        // Assert
        completed.ShouldBe(1);
        renewalService.Verify(r => r.RenewDueTokensAsync(It.IsAny<CancellationToken>()), Times.Once);
        syncedIds.ShouldBe([succeedingDueId]);
        syncService.Verify(s => s.SyncInstanceAsync(futureDueId, It.IsAny<Guid>(), It.IsAny<CancellationToken>()), Times.Never);
        syncService.Verify(s => s.SyncInstanceAsync(manualId, It.IsAny<Guid>(), It.IsAny<CancellationToken>()), Times.Never);

        using var verifyContext = new PolyBucketDbContext(options);
        var failedPeer = await verifyContext.FederatedInstances.SingleAsync(i => i.Id == failingDueId);
        failedPeer.NextSyncAt.ShouldNotBeNull();
        failedPeer.NextSyncAt!.Value.ShouldBeGreaterThan(DateTime.UtcNow.AddMinutes(30));
    }

    [Fact(DisplayName = "Worker skips all syncs when site federation is disabled.")]
    public async Task RunDueSyncsOnce_FederationDisabled_ReturnsZero()
    {
        // Arrange
        var options = new DbContextOptionsBuilder<PolyBucketDbContext>()
            .UseInMemoryDatabase(Guid.NewGuid().ToString())
            .Options;

        var syncService = new Mock<IFederationCatalogSyncService>();
        var policy = new Mock<ISiteFederationPolicy>();
        policy.Setup(p => p.GetSnapshotAsync(It.IsAny<CancellationToken>()))
            .ReturnsAsync(new SiteFederationPolicySnapshot(Guid.NewGuid(), false, "Local", "", "", ""));

        var renewalService = new Mock<IFederationTokenRenewalService>();
        var services = new ServiceCollection();
        services.AddScoped(_ => new PolyBucketDbContext(options));
        services.AddScoped(_ => syncService.Object);
        services.AddScoped(_ => policy.Object);
        services.AddScoped(_ => renewalService.Object);
        using var provider = services.BuildServiceProvider();

        var worker = new FederationSyncWorker(
            provider.GetRequiredService<IServiceScopeFactory>(),
            new Mock<ILogger<FederationSyncWorker>>().Object);

        // Act
        var completed = await worker.RunDueSyncsOnceAsync();

        // Assert
        completed.ShouldBe(0);
        renewalService.Verify(r => r.RenewDueTokensAsync(It.IsAny<CancellationToken>()), Times.Never);
        syncService.Verify(
            s => s.SyncInstanceAsync(It.IsAny<Guid>(), It.IsAny<Guid>(), It.IsAny<CancellationToken>()),
            Times.Never);
    }
}
