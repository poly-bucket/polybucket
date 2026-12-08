using PolyBucket.Database.Persistence;

namespace PolyBucket.Api.Features.Federation.StartHandshake.Repository;

public interface IStartHandshakeRepository
{
    PolyBucketDbContext Context { get; }
}