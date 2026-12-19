using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Options;
using PolyBucket.Api.Features.SystemSettings.Services;
using PolyBucket.Api.Settings;

namespace PolyBucket.Api.Features.Mcp.Middleware;

public sealed class McpAvailabilityMiddleware(RequestDelegate next, IOptions<McpSettings> mcpSettings)
{
    public async Task InvokeAsync(HttpContext context)
    {
        var settings = mcpSettings.Value;
        if (!settings.Enabled || !IsMcpPath(context.Request.Path, settings.EndpointPath))
        {
            await next(context);
            return;
        }

        var portalSettings = context.RequestServices.GetRequiredService<IMcpPortalSettingsService>();
        var enabled = await portalSettings.IsPortalEnabledForRequestsAsync(context.RequestAborted);
        if (!enabled)
        {
            context.Response.StatusCode = StatusCodes.Status404NotFound;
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