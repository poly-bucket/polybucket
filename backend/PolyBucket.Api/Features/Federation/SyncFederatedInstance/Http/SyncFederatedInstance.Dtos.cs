namespace PolyBucket.Api.Features.Federation.SyncFederatedInstance.Http;

public class SyncFederatedInstanceResponse
{
    public Guid InstanceId { get; set; }
    public int DiscoveredCount { get; set; }
    public int ImportedCount { get; set; }
    public int UpdatedCount { get; set; }
    public int DeletedCount { get; set; }
    public int FailedCount { get; set; }
    public DateTime LastSyncAt { get; set; }
    public DateTime? NextSyncAt { get; set; }
}
