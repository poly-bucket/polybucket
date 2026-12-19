using Microsoft.EntityFrameworkCore;
using PolyBucket.Database.Entities.ApiManagement;
using PolyBucket.Database.Persistence;

namespace PolyBucket.Api.Features.ApiManagement.RevokeApiKey.Repository;

public class RevokeApiKeyRepository(PolyBucketDbContext context) : IRevokeApiKeyRepository
{
    public Task<ApiKey?> GetByIdAsync(Guid id, CancellationToken cancellationToken = default) =>
        context.ApiKeys.FirstOrDefaultAsync(k => k.Id == id, cancellationToken);

    public Task SaveAsync(CancellationToken cancellationToken = default) =>
        context.SaveChangesAsync(cancellationToken);
}