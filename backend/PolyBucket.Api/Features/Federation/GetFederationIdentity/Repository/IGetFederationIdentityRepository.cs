using PolyBucket.Database.Persistence;

namespace PolyBucket.Api.Features.Federation.GetFederationIdentity.Repository;

public interface IGetFederationIdentityRepository
{
    PolyBucketDbContext Context { get; }
}