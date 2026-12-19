using PolyBucket.Api.Features.ACL.Domain;
using PolyBucket.Api.Features.ACL.Services;
using PolyBucket.Api.Features.ApiManagement.RevokeApiKey.Repository;

namespace PolyBucket.Api.Features.ApiManagement.RevokeApiKey.Domain;

public class RevokeApiKeyService(
    IRevokeApiKeyRepository repository,
    IPermissionService permissionService) : IRevokeApiKeyService
{
    public async Task<RevokeApiKeyOutcome> RevokeAsync(
        Guid actorUserId,
        Guid apiKeyId,
        string? reason,
        CancellationToken cancellationToken = default)
    {
        var apiKey = await repository.GetByIdAsync(apiKeyId, cancellationToken);
        if (apiKey == null)
        {
            return new RevokeApiKeyOutcome(RevokeApiKeyOutcomeKind.NotFound);
        }

        var isOwner = apiKey.UserId == actorUserId;
        var isAdmin = await permissionService.HasPermissionAsync(actorUserId, PermissionConstants.API_ADMIN_ACCESS);
        if (!isOwner && !isAdmin)
        {
            return new RevokeApiKeyOutcome(RevokeApiKeyOutcomeKind.Forbidden);
        }

        if (!apiKey.IsActive && apiKey.RevokedAt.HasValue)
        {
            return new RevokeApiKeyOutcome(RevokeApiKeyOutcomeKind.Success);
        }

        var now = DateTime.UtcNow;
        apiKey.IsActive = false;
        apiKey.RevokedAt = now;
        apiKey.RevokeReason = string.IsNullOrWhiteSpace(reason) ? "Revoked by user" : reason.Trim();
        apiKey.UpdatedById = actorUserId;
        apiKey.UpdatedAt = now;

        await repository.SaveAsync(cancellationToken);
        return new RevokeApiKeyOutcome(RevokeApiKeyOutcomeKind.Success);
    }
}