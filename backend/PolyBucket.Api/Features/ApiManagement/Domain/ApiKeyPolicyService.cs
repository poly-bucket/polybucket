using System.Text.Json;
using System.Text.Json.Serialization;
using Microsoft.EntityFrameworkCore;
using PolyBucket.Api.Features.ACL.Services;
using PolyBucket.Api.Features.SystemSettings.Domain;
using PolyBucket.Database.Entities.ApiManagement;
using PolyBucket.Database.Entities.ACL;
using PolyBucket.Database.Entities.SystemSettings;
using PolyBucket.Database.Persistence;

namespace PolyBucket.Api.Features.ApiManagement.Domain;

public sealed class ApiKeyPolicyService(
    PolyBucketDbContext context,
    IPermissionService permissionService) : IApiKeyPolicyService
{
    private static readonly JsonSerializerOptions JsonOptions = new()
    {
        PropertyNamingPolicy = JsonNamingPolicy.CamelCase,
        Converters = { new JsonStringEnumConverter(JsonNamingPolicy.CamelCase) }
    };

    public async Task<ApiKeyPolicyDocument> GetPolicyAsync(CancellationToken cancellationToken = default)
    {
        var row = await context.SystemSettings.AsNoTracking()
            .FirstOrDefaultAsync(s => s.Key == SystemSettingKeys.ApiKeyPolicy, cancellationToken);

        if (row is null || string.IsNullOrWhiteSpace(row.Value))
        {
            return ApiKeyPolicyDefaults.Create();
        }

        try
        {
            var document = JsonSerializer.Deserialize<ApiKeyPolicyDocument>(row.Value, JsonOptions);
            return document ?? ApiKeyPolicyDefaults.Create();
        }
        catch (JsonException)
        {
            return ApiKeyPolicyDefaults.Create();
        }
    }

    public async Task<SaveApiKeyPolicyResult> SavePolicyAsync(
        ApiKeyPolicyDocument policy,
        CancellationToken cancellationToken = default)
    {
        var validationError = ValidatePolicyDocument(policy);
        if (validationError is not null)
        {
            return new SaveApiKeyPolicyResult(SaveApiKeyPolicyResultKind.Invalid, validationError);
        }

        var json = JsonSerializer.Serialize(policy, JsonOptions);
        var existing = await context.SystemSettings
            .FirstOrDefaultAsync(s => s.Key == SystemSettingKeys.ApiKeyPolicy, cancellationToken);

        if (existing is null)
        {
            context.SystemSettings.Add(new SystemSetting
            {
                Key = SystemSettingKeys.ApiKeyPolicy,
                Value = json
            });
        }
        else
        {
            existing.Value = json;
        }

        await context.SaveChangesAsync(cancellationToken);
        return new SaveApiKeyPolicyResult(SaveApiKeyPolicyResultKind.Success, null);
    }

    public async Task<ApiKeyOwnerRoleTier> ResolveOwnerTierAsync(Guid userId, CancellationToken cancellationToken = default)
    {
        if (await permissionService.IsAdminAsync(userId))
        {
            return ApiKeyOwnerRoleTier.Admin;
        }

        var user = await context.Users
            .AsNoTracking()
            .Include(u => u.Role)
            .Include(u => u.UserRoles)
            .ThenInclude(ur => ur.Role)
            .FirstOrDefaultAsync(u => u.Id == userId, cancellationToken);

        if (user is null)
        {
            return ApiKeyOwnerRoleTier.User;
        }

        var roles = UserRoleMembership.RolesOf(user);
        if (roles.Any(r => r.Name.Equals("Moderator", StringComparison.OrdinalIgnoreCase)))
        {
            return ApiKeyOwnerRoleTier.Moderator;
        }

        return ApiKeyOwnerRoleTier.User;
    }

    public async Task<bool> CanUserCreateKeysAsync(Guid userId, CancellationToken cancellationToken = default)
    {
        var policy = await GetPolicyAsync(cancellationToken);
        return policy.CreationAudience switch
        {
            ApiKeyCreationAudience.Off => false,
            ApiKeyCreationAudience.Admins => await permissionService.IsAdminAsync(userId),
            ApiKeyCreationAudience.Moderators => await permissionService.IsAdminAsync(userId)
                || await ResolveOwnerTierAsync(userId, cancellationToken) == ApiKeyOwnerRoleTier.Moderator,
            ApiKeyCreationAudience.AllUsers => true,
            _ => false
        };
    }

    public ApiKeyRoleCeiling GetCeilingForTier(ApiKeyPolicyDocument policy, ApiKeyOwnerRoleTier tier)
    {
        if (policy.Ceilings.TryGetValue(tier.ToString(), out var ceiling) && ceiling is not null)
        {
            return ceiling;
        }

        return ApiKeyPolicyDefaults.Create().Ceilings[tier.ToString()];
    }

    public ApiKeyCreateScopeValidation ValidateScopesForCreate(
        ApiKeyPolicyDocument policy,
        ApiKeyOwnerRoleTier tier,
        string[] scopeIds)
    {
        var distinct = (scopeIds ?? Array.Empty<string>()).Distinct(StringComparer.Ordinal).ToArray();
        if (distinct.Length == 0)
        {
            return new ApiKeyCreateScopeValidation(false, "At least one scope is required.", false);
        }

        var ceiling = GetCeilingForTier(policy, tier);
        var allowedScopeSet = ceiling.Scopes.ToHashSet(StringComparer.Ordinal);

        foreach (var scopeId in distinct)
        {
            if (!ApiKeyScopeCatalog.TryGet(scopeId, out var definition) || definition is null)
            {
                return new ApiKeyCreateScopeValidation(false, $"Scope '{scopeId}' is not valid.", false);
            }

            if (!allowedScopeSet.Contains(scopeId))
            {
                return new ApiKeyCreateScopeValidation(false, $"Scope '{scopeId}' is not allowed for your role.", false);
            }

            if (!ApiKeyScopeCatalog.IsAuthLevelAllowed(definition.AuthLevel, ceiling.MaxAuthLevel))
            {
                return new ApiKeyCreateScopeValidation(false, $"Scope '{scopeId}' exceeds the auth level for your role.", false);
            }
        }

        return new ApiKeyCreateScopeValidation(true, null, false);
    }

    public string[] GetEffectiveScopes(ApiKeyPolicyDocument policy, ApiKeyOwnerRoleTier tier, string[] savedScopes)
    {
        var ceiling = GetCeilingForTier(policy, tier);
        var allowed = ceiling.Scopes.ToHashSet(StringComparer.Ordinal);
        return (savedScopes ?? Array.Empty<string>())
            .Where(scopeId =>
            {
                if (!allowed.Contains(scopeId))
                {
                    return false;
                }

                return ApiKeyScopeCatalog.TryGet(scopeId, out var definition)
                    && definition is not null
                    && ApiKeyScopeCatalog.IsAuthLevelAllowed(definition.AuthLevel, ceiling.MaxAuthLevel);
            })
            .Distinct(StringComparer.Ordinal)
            .ToArray();
    }

    public string[] GetEffectivePermissions(ApiKeyPolicyDocument policy, ApiKeyOwnerRoleTier tier, ApiKey apiKey)
    {
        var savedScopes = apiKey.Scopes ?? Array.Empty<string>();
        if (savedScopes.Length > 0)
        {
            var effectiveScopes = GetEffectiveScopes(policy, tier, savedScopes);
            return ApiKeyScopeCatalog.ExpandPermissions(effectiveScopes)
                .Where(ApiKeyAllowedPermissions.IsAllowed)
                .ToArray();
        }

        var allowedPermissionSet = ApiKeyScopeCatalog
            .ExpandPermissions(GetEffectiveScopes(policy, tier, GetCeilingForTier(policy, tier).Scopes))
            .ToHashSet(StringComparer.Ordinal);

        return (apiKey.Permissions ?? Array.Empty<string>())
            .Where(p => allowedPermissionSet.Contains(p) && ApiKeyAllowedPermissions.IsAllowed(p))
            .Distinct(StringComparer.Ordinal)
            .ToArray();
    }

    public IReadOnlyList<ApiKeyScopeOption> GetSelectableScopeOptions(ApiKeyPolicyDocument policy, ApiKeyOwnerRoleTier tier)
    {
        var ceiling = GetCeilingForTier(policy, tier);
        var allowed = ceiling.Scopes.ToHashSet(StringComparer.Ordinal);
        var options = new List<ApiKeyScopeOption>();

        foreach (var definition in ApiKeyScopeCatalog.All)
        {
            if (!allowed.Contains(definition.Id))
            {
                continue;
            }

            if (!ApiKeyScopeCatalog.IsAuthLevelAllowed(definition.AuthLevel, ceiling.MaxAuthLevel))
            {
                continue;
            }

            options.Add(new ApiKeyScopeOption(
                definition.Id,
                definition.Label,
                definition.AuthLevel,
                definition.McpTools.ToArray()));
        }

        return options;
    }

    private static string? ValidatePolicyDocument(ApiKeyPolicyDocument policy)
    {
        foreach (var tierName in new[] { nameof(ApiKeyOwnerRoleTier.User), nameof(ApiKeyOwnerRoleTier.Moderator), nameof(ApiKeyOwnerRoleTier.Admin) })
        {
            if (!policy.Ceilings.TryGetValue(tierName, out var ceiling) || ceiling is null)
            {
                return $"Ceiling for {tierName} is required.";
            }

            foreach (var scopeId in ceiling.Scopes ?? Array.Empty<string>())
            {
                if (!ApiKeyScopeCatalog.TryGet(scopeId, out var definition) || definition is null)
                {
                    return $"Unknown scope '{scopeId}' in {tierName} ceiling.";
                }

                if (!ApiKeyScopeCatalog.IsAuthLevelAllowed(definition.AuthLevel, ceiling.MaxAuthLevel))
                {
                    return $"Scope '{scopeId}' exceeds max auth level for {tierName}.";
                }
            }
        }

        return null;
    }
}