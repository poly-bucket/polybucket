using PolyBucket.Api.Features.ApiManagement.Domain;

namespace PolyBucket.Api.Features.ApiManagement.GetApiKeyOptions.Domain;

public interface IGetApiKeyOptionsService
{
    Task<ApiKeyUserOptions> GetForUserAsync(Guid userId, CancellationToken cancellationToken = default);
}

public sealed record ApiKeyUserOptions(
    bool CanCreate,
    ApiKeyAuthLevel MaxAuthLevel,
    IReadOnlyList<ApiKeyUserScopeOption> Scopes);

public sealed record ApiKeyUserScopeOption(
    string Id,
    string Label,
    ApiKeyAuthLevel AuthLevel,
    string[] McpTools);