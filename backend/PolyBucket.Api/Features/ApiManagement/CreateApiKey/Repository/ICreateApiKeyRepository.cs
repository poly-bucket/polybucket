using PolyBucket.Database.Entities.ApiManagement;

namespace PolyBucket.Api.Features.ApiManagement.CreateApiKey.Repository;

public interface ICreateApiKeyRepository
{
    Task<ApiKey> AddAsync(ApiKey apiKey, CancellationToken cancellationToken = default);
}