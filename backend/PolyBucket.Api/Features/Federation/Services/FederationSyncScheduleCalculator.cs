using PolyBucket.Database.Entities.Federation;

namespace PolyBucket.Api.Features.Federation.Services;

public static class FederationSyncScheduleCalculator
{
    public const int FallbackIntervalMinutes = 60;

    public static DateTime CalculateNextSyncAt(DateTime fromUtc, SyncInterval? syncInterval, int defaultSyncIntervalMinutes)
    {
        return syncInterval switch
        {
            SyncInterval.Daily => fromUtc.AddDays(1),
            SyncInterval.Weekly => fromUtc.AddDays(7),
            SyncInterval.Monthly => fromUtc.AddDays(30),
            _ => fromUtc.AddMinutes(defaultSyncIntervalMinutes > 0 ? defaultSyncIntervalMinutes : FallbackIntervalMinutes)
        };
    }
}
