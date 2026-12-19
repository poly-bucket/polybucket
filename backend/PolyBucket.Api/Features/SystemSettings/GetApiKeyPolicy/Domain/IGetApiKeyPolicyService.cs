using PolyBucket.Api.Features.ApiManagement.Domain;

namespace PolyBucket.Api.Features.SystemSettings.GetApiKeyPolicy.Domain;

public interface IGetApiKeyPolicyService
{
    Task<ApiKeyPolicyDocument> GetAsync(CancellationToken cancellationToken = default);
}