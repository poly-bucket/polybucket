using PolyBucket.Api.Features.ApiManagement.Domain;
using PolyBucket.Api.Features.ApiManagement.ListApiKeys.Repository;

namespace PolyBucket.Api.Features.ApiManagement.ListApiKeys.Domain;

public class ListApiKeysService(
    IListApiKeysRepository repository,
    IApiKeyPolicyService policyService) : IListApiKeysService
{
    public async Task<IReadOnlyList<ApiKeyListItem>> ListForUserAsync(Guid userId, CancellationToken cancellationToken = default)
    {
        var keys = await repository.ListForUserAsync(userId, cancellationToken);
        var policy = await policyService.GetPolicyAsync(cancellationToken);
        var tier = await policyService.ResolveOwnerTierAsync(userId, cancellationToken);

        return keys.Select(k =>
        {
            var savedScopes = k.Scopes ?? Array.Empty<string>();
            var effectiveScopes = policyService.GetEffectiveScopes(policy, tier, savedScopes);
            return new ApiKeyListItem(
                k.Id,
                k.Name,
                k.Key,
                k.Description,
                savedScopes,
                effectiveScopes,
                k.Permissions,
                k.IsActive,
                k.ExpiresAt,
                k.LastUsedAt,
                k.RateLimitPerHour,
                k.RateLimitPerDay,
                k.TotalRequests,
                k.RevokedAt,
                k.CreatedAt);
        }).ToList();
    }
}