using System.Security.Claims;
using PolyBucket.Api.Features.ACL.Domain;

namespace PolyBucket.Api.Features.ApiManagement.Authentication;

public static class ApiKeyPrincipalExtensions
{
    public static bool IsApiKeyPrincipal(this ClaimsPrincipal user) =>
        user.Identities.Any(i =>
            i.IsAuthenticated &&
            string.Equals(i.AuthenticationType, ApiKeyAuthenticationDefaults.AuthenticationScheme, StringComparison.Ordinal))
        || user.HasClaim(c => c.Type == ApiKeyAuthenticationDefaults.ApiKeyIdClaimType);

    public static bool HasAllApiKeyPermissionClaims(this ClaimsPrincipal user, IReadOnlyList<string> permissions)
    {
        if (permissions.Count == 0)
        {
            return true;
        }

        var keyPermissions = user
            .FindAll(ApiKeyAuthenticationDefaults.PermissionClaimType)
            .Select(c => c.Value)
            .ToHashSet(StringComparer.Ordinal);

        foreach (var permission in permissions)
        {
            if (!keyPermissions.Contains(permission))
            {
                return false;
            }
        }

        return true;
    }

    public static readonly IReadOnlyList<string> ModelDownloadHttpPermissions =
    [
        PermissionConstants.API_READ_ACCESS,
        PermissionConstants.MODEL_DOWNLOAD
    ];

    public static readonly IReadOnlyList<string> ModelUploadHttpPermissions =
    [
        PermissionConstants.API_WRITE_ACCESS,
        PermissionConstants.MODEL_CREATE,
        PermissionConstants.MODEL_UPLOAD_FILES
    ];
}