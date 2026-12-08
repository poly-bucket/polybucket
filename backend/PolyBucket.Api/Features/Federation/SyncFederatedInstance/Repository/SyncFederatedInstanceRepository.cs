using PolyBucket.Database.Persistence;

namespace PolyBucket.Api.Features.Federation.SyncFederatedInstance.Repository;

public class SyncFederatedInstanceRepository(PolyBucketDbContext context) : ISyncFederatedInstanceRepository
{
    public PolyBucketDbContext Context { get; } = context;
}
