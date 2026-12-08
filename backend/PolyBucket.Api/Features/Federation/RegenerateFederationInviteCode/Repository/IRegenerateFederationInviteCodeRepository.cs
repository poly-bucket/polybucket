using PolyBucket.Database.Persistence;

namespace PolyBucket.Api.Features.Federation.RegenerateFederationInviteCode.Repository;

public interface IRegenerateFederationInviteCodeRepository
{
    PolyBucketDbContext Context { get; }
}