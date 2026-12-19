using PolyBucket.Database.Entities.ApiManagement;
using PolyBucket.Database.Persistence;

namespace PolyBucket.Api.Features.ApiManagement.CreateApiKey.Repository;

public class CreateApiKeyRepository(PolyBucketDbContext context) : ICreateApiKeyRepository
{
    public async Task<ApiKey> AddAsync(ApiKey apiKey, CancellationToken cancellationToken = default)
    {
        context.ApiKeys.Add(apiKey);
        await context.SaveChangesAsync(cancellationToken);
        return apiKey;
    }
}