using PolyBucket.Database.Persistence;

namespace PolyBucket.Api.Features.Federation.RegenerateFederationInviteCode.Repository;

public class RegenerateFederationInviteCodeRepository(PolyBucketDbContext context) : IRegenerateFederationInviteCodeRepository
{
    public PolyBucketDbContext Context { get; } = context;
}