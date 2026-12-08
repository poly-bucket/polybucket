using PolyBucket.Database.Persistence;

namespace PolyBucket.Api.Features.Federation.StartHandshake.Repository;

public class StartHandshakeRepository(PolyBucketDbContext context) : IStartHandshakeRepository
{
    public PolyBucketDbContext Context { get; } = context;
}