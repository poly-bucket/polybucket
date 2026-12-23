using Microsoft.AspNetCore.Http;

namespace PolyBucket.Api.Middleware;

public static class ImpersonationRestrictedPaths
{
    public static bool IsRestricted(string method, PathString path)
    {
        var value = path.Value ?? string.Empty;
        if (value.Equals("/api/auth/account/export", StringComparison.OrdinalIgnoreCase))
        {
            return true;
        }

        if (value.Equals("/api/api-keys", StringComparison.OrdinalIgnoreCase))
        {
            return true;
        }

        if (value.StartsWith("/api/api-keys/", StringComparison.OrdinalIgnoreCase)
            && HttpMethods.IsDelete(method))
        {
            return true;
        }

        if (HttpMethods.IsGet(method) || HttpMethods.IsHead(method) || HttpMethods.IsOptions(method))
        {
            return false;
        }

        if (value.Equals("/api/auth/account/delete", StringComparison.OrdinalIgnoreCase)
            || value.Equals("/api/ChangePassword/change", StringComparison.OrdinalIgnoreCase)
            || value.Equals("/api/ChangePassword/skip", StringComparison.OrdinalIgnoreCase)
            || value.Equals("/api/auth/email-change", StringComparison.OrdinalIgnoreCase)
            || value.Equals("/api/auth/2fa/enable", StringComparison.OrdinalIgnoreCase)
            || value.Equals("/api/auth/2fa/disable", StringComparison.OrdinalIgnoreCase)
            || value.Equals("/api/auth/2fa/initialize", StringComparison.OrdinalIgnoreCase)
            || value.Equals("/api/auth/2fa/regenerate-backup-codes", StringComparison.OrdinalIgnoreCase)
            || value.Equals("/api/auth/recovery-codes/regenerate", StringComparison.OrdinalIgnoreCase)
            || value.Equals("/api/auth/recovery-codes/acknowledge", StringComparison.OrdinalIgnoreCase)
            || value.Equals("/api/auth/account/sessions/revoke-all", StringComparison.OrdinalIgnoreCase)
            || value.Equals("/api/auth/impersonation", StringComparison.OrdinalIgnoreCase)
            || value.Equals("/api/plugins/install", StringComparison.OrdinalIgnoreCase))
        {
            return true;
        }

        if (value.StartsWith("/api/auth/oauth/", StringComparison.OrdinalIgnoreCase))
        {
            return true;
        }

        if (value.StartsWith("/api/plugins/marketplace/", StringComparison.OrdinalIgnoreCase)
            && value.EndsWith("/install", StringComparison.OrdinalIgnoreCase))
        {
            return true;
        }

        if (HttpMethods.IsDelete(method)
            && value.StartsWith("/api/plugins/", StringComparison.OrdinalIgnoreCase)
            && !value.StartsWith("/api/plugins/marketplace/", StringComparison.OrdinalIgnoreCase))
        {
            var remainder = value["/api/plugins/".Length..];
            if (!remainder.Contains('/', StringComparison.Ordinal)
                && !remainder.Equals("install", StringComparison.OrdinalIgnoreCase))
            {
                return true;
            }
        }

        return value.StartsWith("/api/auth/account/sessions/", StringComparison.OrdinalIgnoreCase)
            && value.EndsWith("/revoke", StringComparison.OrdinalIgnoreCase);
    }
}