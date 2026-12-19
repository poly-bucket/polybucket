using PolyBucket.Api.Features.ApiManagement.Domain;

namespace PolyBucket.Api.Features.ApiManagement.GetApiKeyOptions.Domain;

public sealed class GetApiKeyOptionsService(IApiKeyPolicyService policyService) : IGetApiKeyOptionsService
{
    public async Task<ApiKeyUserOptions> GetForUserAsync(Guid userId, CancellationToken cancellationToken = default)
    {
        var policy = await policyService.GetPolicyAsync(cancellationToken);
        var tier = await policyService.ResolveOwnerTierAsync(userId, cancellationToken);
        var ceiling = policyService.GetCeilingForTier(policy, tier);
        var canCreate = await policyService.CanUserCreateKeysAsync(userId, cancellationToken);
        var scopes = policyService.GetSelectableScopeOptions(policy, tier);

        return new ApiKeyUserOptions(
            canCreate,
            ceiling.MaxAuthLevel,
            scopes.Select(s => new ApiKeyUserScopeOption(s.Id, s.Label, s.AuthLevel, s.McpTools)).ToList());
    }
}