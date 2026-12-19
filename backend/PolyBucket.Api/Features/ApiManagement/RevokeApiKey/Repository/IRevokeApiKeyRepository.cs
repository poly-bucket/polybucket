using PolyBucket.Database.Entities.ApiManagement;

namespace PolyBucket.Api.Features.ApiManagement.RevokeApiKey.Repository;

public interface IRevokeApiKeyRepository
{
    Task<ApiKey?> GetByIdAsync(Guid id, CancellationToken cancellationToken = default);
    Task SaveAsync(CancellationToken cancellationToken = default);
}