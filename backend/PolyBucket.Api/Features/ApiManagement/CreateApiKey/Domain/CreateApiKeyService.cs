using static BCrypt.Net.BCrypt;
using PolyBucket.Api.Features.ACL.Domain;
using PolyBucket.Api.Features.ACL.Services;
using PolyBucket.Api.Features.ApiManagement.CreateApiKey.Repository;
using PolyBucket.Api.Features.ApiManagement.Domain;
using PolyBucket.Database.Entities.ApiManagement;

namespace PolyBucket.Api.Features.ApiManagement.CreateApiKey.Domain;

public class CreateApiKeyService(
    ICreateApiKeyRepository repository,
    IPermissionService permissionService,
    IApiKeyPolicyService policyService) : ICreateApiKeyService
{
    public async Task<CreateApiKeyResult> CreateAsync(Guid userId, CreateApiKeyCommand command, CancellationToken cancellationToken = default)
    {
        if (string.IsNullOrWhiteSpace(command.Name))
        {
            return new CreateApiKeyResult(null, "Name is required.", false);
        }

        if (command.ExpiresAt.HasValue && command.ExpiresAt.Value <= DateTime.UtcNow)
        {
            return new CreateApiKeyResult(null, "ExpiresAt must be in the future.", false);
        }

        if (!await policyService.CanUserCreateKeysAsync(userId, cancellationToken))
        {
            return new CreateApiKeyResult(null, "API key creation is disabled for your account.", true);
        }

        var policy = await policyService.GetPolicyAsync(cancellationToken);
        var tier = await policyService.ResolveOwnerTierAsync(userId, cancellationToken);
        var scopes = (command.Scopes ?? Array.Empty<string>())
            .Distinct(StringComparer.Ordinal)
            .ToArray();

        var scopeValidation = policyService.ValidateScopesForCreate(policy, tier, scopes);
        if (!scopeValidation.IsValid)
        {
            return new CreateApiKeyResult(
                null,
                scopeValidation.ErrorMessage ?? "Invalid scopes.",
                scopeValidation.IsForbidden);
        }

        var permissions = ApiKeyScopeCatalog.ExpandPermissions(scopes).Distinct(StringComparer.Ordinal).ToArray();
        foreach (var permission in permissions)
        {
            if (!ApiKeyAllowedPermissions.IsAllowed(permission))
            {
                return new CreateApiKeyResult(null, $"Permission '{permission}' cannot be assigned to an API key.", false);
            }

            if (!await permissionService.HasPermissionAsync(userId, permission))
            {
                return new CreateApiKeyResult(null, $"You do not have permission '{permission}' and cannot grant it on a key.", true);
            }
        }

        var canOverrideRateLimit = await permissionService.HasPermissionAsync(userId, PermissionConstants.API_RATE_LIMIT_OVERRIDE);

        var (publicKey, secret, bearerToken) = ApiKeyCredentialGenerator.Generate();
        var now = DateTime.UtcNow;
        var entity = new ApiKey
        {
            Id = Guid.NewGuid(),
            Name = command.Name.Trim(),
            Description = command.Description?.Trim(),
            Key = publicKey,
            SecretHash = HashPassword(secret),
            UserId = userId,
            IsActive = true,
            ExpiresAt = command.ExpiresAt,
            Scopes = scopes,
            Permissions = permissions,
            RateLimitPerHour = canOverrideRateLimit && command.RateLimitPerHour is > 0
                ? command.RateLimitPerHour.Value
                : 1000,
            RateLimitPerDay = canOverrideRateLimit && command.RateLimitPerDay is > 0
                ? command.RateLimitPerDay.Value
                : 10000,
            CreatedById = userId,
            CreatedAt = now,
            UpdatedById = userId,
            UpdatedAt = now
        };

        await repository.AddAsync(entity, cancellationToken);

        return new CreateApiKeyResult(
            new CreateApiKeyResponse(
                entity.Id,
                entity.Name,
                entity.Key,
                secret,
                bearerToken,
                entity.Scopes,
                entity.Permissions,
                entity.ExpiresAt,
                entity.RateLimitPerHour,
                entity.RateLimitPerDay,
                entity.CreatedAt),
            null,
            false);
    }
}