namespace PolyBucket.Api.Features.ApiManagement.ListApiKeys.Domain;

public interface IListApiKeysService
{
    Task<IReadOnlyList<ApiKeyListItem>> ListForUserAsync(Guid userId, CancellationToken cancellationToken = default);
}

public sealed record ApiKeyListItem(
    Guid Id,
    string Name,
    string Key,
    string? Description,
    string[] Scopes,
    string[] EffectiveScopes,
    string[] Permissions,
    bool IsActive,
    DateTime? ExpiresAt,
    DateTime? LastUsedAt,
    int RateLimitPerHour,
    int RateLimitPerDay,
    long TotalRequests,
    DateTime? RevokedAt,
    DateTime CreatedAt);