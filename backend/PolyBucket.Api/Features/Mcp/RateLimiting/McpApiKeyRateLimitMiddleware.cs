using Microsoft.AspNetCore.Authentication;
using Microsoft.Extensions.DependencyInjection;
using PolyBucket.Api.Features.ApiManagement.Authentication;
using PolyBucket.Api.Features.ACL.Domain;
using PolyBucket.Api.Features.ACL.Services;
using PolyBucket.Api.Settings;
using Microsoft.Extensions.Options;

namespace PolyBucket.Api.Features.Mcp.RateLimiting;

public class McpApiKeyRateLimitMiddleware(
    RequestDelegate next,
    IOptions<McpSettings> mcpSettings,
    IApiKeyRateLimitService rateLimitService)
{
    public async Task InvokeAsync(HttpContext context)
    {
        var settings = mcpSettings.Value;
        if (!settings.Enabled || !IsMcpPath(context.Request.Path, settings.EndpointPath))
        {
            await next(context);
            return;
        }

        var apiKeyAuth = await context.AuthenticateAsync(ApiKeyAuthenticationDefaults.AuthenticationScheme);
        if (apiKeyAuth.Succeeded && apiKeyAuth.Principal is not null)
        {
            context.User = apiKeyAuth.Principal;
        }

        var user = context.User;
        if (user?.Identity?.IsAuthenticated != true)
        {
            await next(context);
            return;
        }

        var apiKeyIdText = user.FindFirst(ApiKeyAuthenticationDefaults.ApiKeyIdClaimType)?.Value;
        if (!Guid.TryParse(apiKeyIdText, out var apiKeyId))
        {
            await next(context);
            return;
        }

        var userIdText = user.FindFirst(System.Security.Claims.ClaimTypes.NameIdentifier)?.Value;
        if (Guid.TryParse(userIdText, out var userId))
        {
            var permissionService = context.RequestServices.GetRequiredService<IPermissionService>();
            if (await permissionService.HasPermissionAsync(userId, PermissionConstants.API_RATE_LIMIT_OVERRIDE))
            {
                await next(context);
                return;
            }
        }

        _ = int.TryParse(user.FindFirst(ApiKeyAuthenticationDefaults.RateLimitPerHourClaimType)?.Value, out var hourly);
        _ = int.TryParse(user.FindFirst(ApiKeyAuthenticationDefaults.RateLimitPerDayClaimType)?.Value, out var daily);

        var result = rateLimitService.Check(apiKeyId, hourly, daily);
        if (!result.IsAllowed)
        {
            context.Response.StatusCode = StatusCodes.Status429TooManyRequests;
            if (result.RetryAfter is { } retryAfter)
            {
                context.Response.Headers.RetryAfter = ((int)Math.Ceiling(retryAfter.TotalSeconds)).ToString();
            }

            await context.Response.WriteAsJsonAsync(new { message = "API key rate limit exceeded." });
            return;
        }

        await next(context);
    }

    private static bool IsMcpPath(PathString path, string endpointPath)
    {
        if (string.IsNullOrWhiteSpace(endpointPath))
        {
            return false;
        }

        return path.StartsWithSegments(endpointPath.TrimEnd('/'), StringComparison.OrdinalIgnoreCase);
    }
}