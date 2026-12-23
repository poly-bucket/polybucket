using Microsoft.AspNetCore.Authorization;
using PolyBucket.Api.Features.ACL.Services;
using PolyBucket.Api.Features.ApiManagement.Authentication;

namespace PolyBucket.Api.Features.Mcp.Authorization;

public class McpPermissionAuthorizationHandler(IPermissionService permissionService)
    : AuthorizationHandler<McpPermissionRequirement>
{
    protected override async Task HandleRequirementAsync(
        AuthorizationHandlerContext context,
        McpPermissionRequirement requirement)
    {
        if (requirement.Permissions.Count == 0)
        {
            context.Succeed(requirement);
            return;
        }

        var userIdText = context.User.FindFirst(System.Security.Claims.ClaimTypes.NameIdentifier)?.Value;
        if (!Guid.TryParse(userIdText, out var userId))
        {
            return;
        }

        var keyPermissions = context.User
            .FindAll(ApiKeyAuthenticationDefaults.PermissionClaimType)
            .Select(c => c.Value)
            .ToHashSet(StringComparer.Ordinal);

        var isApiKeyPrincipal = context.User.Identities.Any(i =>
            i.AuthenticationType == ApiKeyAuthenticationDefaults.AuthenticationScheme)
            || string.Equals(
                context.User.FindFirst(System.Security.Claims.ClaimTypes.AuthenticationMethod)?.Value,
                ApiKeyAuthenticationDefaults.AuthenticationScheme,
                StringComparison.Ordinal);

        foreach (var permission in requirement.Permissions)
        {
            if (isApiKeyPrincipal && !keyPermissions.Contains(permission))
            {
                return;
            }

            if (!await permissionService.HasPermissionAsync(userId, permission))
            {
                return;
            }
        }

        context.Succeed(requirement);
    }
}