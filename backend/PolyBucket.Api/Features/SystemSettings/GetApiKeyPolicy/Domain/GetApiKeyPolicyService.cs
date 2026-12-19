using PolyBucket.Api.Features.ApiManagement.Domain;

namespace PolyBucket.Api.Features.SystemSettings.GetApiKeyPolicy.Domain;

public sealed class GetApiKeyPolicyService(IApiKeyPolicyService policyService) : IGetApiKeyPolicyService
{
    public Task<ApiKeyPolicyDocument> GetAsync(CancellationToken cancellationToken = default) =>
        policyService.GetPolicyAsync(cancellationToken);
}