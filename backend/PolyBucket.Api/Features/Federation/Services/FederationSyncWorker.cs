using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Logging;
using PolyBucket.Api.Features.Federation.SyncFederatedInstance.Domain;
using PolyBucket.Api.Features.SystemSettings.Services;
using PolyBucket.Database.Entities.Federation;
using PolyBucket.Database.Persistence;

namespace PolyBucket.Api.Features.Federation.Services;

public class FederationSyncWorker(
    IServiceScopeFactory scopeFactory,
    ILogger<FederationSyncWorker> logger) : BackgroundService
{
    private static readonly TimeSpan PollInterval = TimeSpan.FromSeconds(60);

    protected override async Task ExecuteAsync(CancellationToken stoppingToken)
    {
        while (!stoppingToken.IsCancellationRequested)
        {
            try
            {
                await RunDueSyncsOnceAsync(stoppingToken);
            }
            catch (OperationCanceledException) when (stoppingToken.IsCancellationRequested)
            {
                break;
            }
            catch (Exception ex)
            {
                logger.LogError(ex, "Federation sync worker iteration failed");
            }

            try
            {
                await Task.Delay(PollInterval, stoppingToken);
            }
            catch (OperationCanceledException) when (stoppingToken.IsCancellationRequested)
            {
                break;
            }
        }
    }

    public async Task<int> RunDueSyncsOnceAsync(CancellationToken cancellationToken = default)
    {
        using var scope = scopeFactory.CreateScope();
        var federationPolicy = scope.ServiceProvider.GetRequiredService<ISiteFederationPolicy>();
        var policySnapshot = await federationPolicy.GetSnapshotAsync(cancellationToken);
        if (!policySnapshot.IsEnabled)
        {
            return 0;
        }

        var dbContext = scope.ServiceProvider.GetRequiredService<PolyBucketDbContext>();
        var tokenRenewalService = scope.ServiceProvider.GetRequiredService<IFederationTokenRenewalService>();
        var syncService = scope.ServiceProvider.GetRequiredService<IFederationCatalogSyncService>();
        var now = DateTime.UtcNow;

        try
        {
            await tokenRenewalService.RenewDueTokensAsync(cancellationToken);
        }
        catch (Exception ex)
        {
            logger.LogError(ex, "Federation token renewal pass failed");
        }

        var dueInstanceIds = await dbContext.FederatedInstances
            .AsNoTracking()
            .Where(i => i.IsEnabled
                && i.Status == FederationStatus.Active
                && i.SyncMode == SyncMode.Automatic
                && !string.IsNullOrEmpty(i.TheirToken)
                && (i.NextSyncAt == null || i.NextSyncAt <= now))
            .Select(i => i.Id)
            .ToListAsync(cancellationToken);

        var defaultIntervalMinutes = await dbContext.FederationSettings
            .AsNoTracking()
            .Select(s => s.DefaultSyncIntervalMinutes)
            .FirstOrDefaultAsync(cancellationToken);

        var syncedCount = 0;
        foreach (var instanceId in dueInstanceIds)
        {
            if (cancellationToken.IsCancellationRequested)
            {
                break;
            }

            try
            {
                await syncService.SyncInstanceAsync(instanceId, Guid.Empty, cancellationToken);
                syncedCount++;
            }
            catch (Exception ex)
            {
                logger.LogError(ex, "Scheduled federation sync failed for instance {InstanceId}", instanceId);
                try
                {
                    var failedInstance = await dbContext.FederatedInstances
                        .FirstOrDefaultAsync(i => i.Id == instanceId, cancellationToken);
                    if (failedInstance != null && failedInstance.SyncMode == SyncMode.Automatic)
                    {
                        failedInstance.NextSyncAt = FederationSyncScheduleCalculator.CalculateNextSyncAt(
                            DateTime.UtcNow,
                            failedInstance.SyncInterval,
                            defaultIntervalMinutes);
                        await dbContext.SaveChangesAsync(cancellationToken);
                    }
                }
                catch
                {
                }
            }
        }

        return syncedCount;
    }
}
