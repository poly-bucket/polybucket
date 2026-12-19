using PolyBucket.Api.Features.ApiManagement.Domain;

namespace PolyBucket.Api.Features.SystemSettings.UpdateApiKeyPolicy.Domain;

public sealed class UpdateApiKeyPolicyService(IApiKeyPolicyService policyService) : IUpdateApiKeyPolicyService
{
    public async Task<UpdateApiKeyPolicyResult> UpdateAsync(
        ApiKeyPolicyDocument policy,
        CancellationToken cancellationToken = default)
    {
        var result = await policyService.SavePolicyAsync(policy, cancellationToken);
        return result.Kind switch
        {
            SaveApiKeyPolicyResultKind.Success => new UpdateApiKeyPolicyResult(UpdateApiKeyPolicyResultKind.Success, null),
            SaveApiKeyPolicyResultKind.Invalid => new UpdateApiKeyPolicyResult(
                UpdateApiKeyPolicyResultKind.Invalid,
                result.ErrorMessage),
            _ => new UpdateApiKeyPolicyResult(UpdateApiKeyPolicyResultKind.Invalid, "Invalid policy.")
        };
    }
}