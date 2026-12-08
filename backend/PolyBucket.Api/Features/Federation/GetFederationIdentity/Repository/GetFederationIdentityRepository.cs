using PolyBucket.Database.Persistence;

namespace PolyBucket.Api.Features.Federation.GetFederationIdentity.Repository;

public class GetFederationIdentityRepository(PolyBucketDbContext context) : IGetFederationIdentityRepository
{
    public PolyBucketDbContext Context { get; } = context;
}