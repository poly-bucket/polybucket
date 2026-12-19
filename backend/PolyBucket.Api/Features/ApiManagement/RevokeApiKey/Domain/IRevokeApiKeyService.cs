namespace PolyBucket.Api.Features.ApiManagement.RevokeApiKey.Domain;

public interface IRevokeApiKeyService
{
    Task<RevokeApiKeyOutcome> RevokeAsync(Guid actorUserId, Guid apiKeyId, string? reason, CancellationToken cancellationToken = default);
}

public enum RevokeApiKeyOutcomeKind
{
    Success,
    NotFound,
    Forbidden
}

public sealed record RevokeApiKeyOutcome(RevokeApiKeyOutcomeKind Kind);