namespace PolyBucket.Api.Features.ApiManagement.CreateApiKey.Domain;

public interface ICreateApiKeyService
{
    Task<CreateApiKeyResult> CreateAsync(Guid userId, CreateApiKeyCommand command, CancellationToken cancellationToken = default);
}

public sealed record CreateApiKeyCommand(
    string Name,
    string? Description,
    string[] Scopes,
    DateTime? ExpiresAt,
    int? RateLimitPerHour,
    int? RateLimitPerDay);

public sealed record CreateApiKeyResult(CreateApiKeyResponse? Response, string? ErrorMessage, bool IsForbidden);

public sealed record CreateApiKeyResponse(
    Guid Id,
    string Name,
    string Key,
    string Secret,
    string BearerToken,
    string[] Scopes,
    string[] Permissions,
    DateTime? ExpiresAt,
    int RateLimitPerHour,
    int RateLimitPerDay,
    DateTime CreatedAt);