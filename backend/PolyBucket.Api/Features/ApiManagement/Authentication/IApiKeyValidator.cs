using PolyBucket.Database.Entities.ApiManagement;

namespace PolyBucket.Api.Features.ApiManagement.Authentication;

public interface IApiKeyValidator
{
    Task<ApiKey?> ValidateAsync(string publicKey, string secret, CancellationToken cancellationToken = default);
}