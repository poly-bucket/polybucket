using Microsoft.EntityFrameworkCore;
using PolyBucket.Database.Entities.ApiManagement;
using PolyBucket.Database.Persistence;

namespace PolyBucket.Api.Features.ApiManagement.ListApiKeys.Repository;

public class ListApiKeysRepository(PolyBucketDbContext context) : IListApiKeysRepository
{
    public async Task<IReadOnlyList<ApiKey>> ListForUserAsync(Guid userId, CancellationToken cancellationToken = default) =>
        await context.ApiKeys
            .AsNoTracking()
            .Where(k => k.UserId == userId)
            .OrderByDescending(k => k.CreatedAt)
            .ToListAsync(cancellationToken);
}