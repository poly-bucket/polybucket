using PolyBucket.Database.Persistence;

namespace PolyBucket.Api.Features.Federation.SyncFederatedInstance.Repository;

public interface ISyncFederatedInstanceRepository
{
    PolyBucketDbContext Context { get; }
}
