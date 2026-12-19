using PolyBucket.Api.Features.ApiManagement.Domain;

namespace PolyBucket.Api.Features.SystemSettings.UpdateApiKeyPolicy.Domain;

public interface IUpdateApiKeyPolicyService
{
    Task<UpdateApiKeyPolicyResult> UpdateAsync(ApiKeyPolicyDocument policy, CancellationToken cancellationToken = default);
}

public enum UpdateApiKeyPolicyResultKind
{
    Success,
    Invalid
}

public sealed record UpdateApiKeyPolicyResult(UpdateApiKeyPolicyResultKind Kind, string? ErrorMessage);