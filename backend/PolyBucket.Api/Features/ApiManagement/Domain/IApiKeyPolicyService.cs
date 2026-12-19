using PolyBucket.Database.Entities.ApiManagement;

namespace PolyBucket.Api.Features.ApiManagement.Domain;

public interface IApiKeyPolicyService
{
    Task<ApiKeyPolicyDocument> GetPolicyAsync(CancellationToken cancellationToken = default);
    Task<SaveApiKeyPolicyResult> SavePolicyAsync(ApiKeyPolicyDocument policy, CancellationToken cancellationToken = default);
    Task<ApiKeyOwnerRoleTier> ResolveOwnerTierAsync(Guid userId, CancellationToken cancellationToken = default);
    Task<bool> CanUserCreateKeysAsync(Guid userId, CancellationToken cancellationToken = default);
    ApiKeyRoleCeiling GetCeilingForTier(ApiKeyPolicyDocument policy, ApiKeyOwnerRoleTier tier);
    ApiKeyCreateScopeValidation ValidateScopesForCreate(ApiKeyPolicyDocument policy, ApiKeyOwnerRoleTier tier, string[] scopeIds);
    string[] GetEffectiveScopes(ApiKeyPolicyDocument policy, ApiKeyOwnerRoleTier tier, string[] savedScopes);
    string[] GetEffectivePermissions(ApiKeyPolicyDocument policy, ApiKeyOwnerRoleTier tier, ApiKey apiKey);
    IReadOnlyList<ApiKeyScopeOption> GetSelectableScopeOptions(ApiKeyPolicyDocument policy, ApiKeyOwnerRoleTier tier);
}

public sealed record ApiKeyScopeOption(
    string Id,
    string Label,
    ApiKeyAuthLevel AuthLevel,
    string[] McpTools);

public sealed record ApiKeyCreateScopeValidation(bool IsValid, string? ErrorMessage, bool IsForbidden);

public enum SaveApiKeyPolicyResultKind
{
    Success,
    Invalid
}

public sealed record SaveApiKeyPolicyResult(SaveApiKeyPolicyResultKind Kind, string? ErrorMessage);