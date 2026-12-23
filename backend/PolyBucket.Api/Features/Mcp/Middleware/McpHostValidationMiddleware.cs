using Microsoft.Extensions.Options;
using PolyBucket.Api.Settings;

namespace PolyBucket.Api.Features.Mcp.Middleware;

public class McpHostValidationMiddleware(RequestDelegate next, IOptions<McpSettings> mcpSettings)
{
    public async Task InvokeAsync(HttpContext context)
    {
        var settings = mcpSettings.Value;
        if (!settings.Enabled || settings.NormalizedAllowedHosts.Length == 0 || !IsMcpPath(context.Request.Path, settings.EndpointPath))
        {
            await next(context);
            return;
        }

        var host = context.Request.Host.Host;
        if (!settings.NormalizedAllowedHosts.Contains(host, StringComparer.OrdinalIgnoreCase))
        {
            context.Response.StatusCode = StatusCodes.Status400BadRequest;
            await context.Response.WriteAsync("Invalid host.");
            return;
        }

        await next(context);
    }

    private static bool IsMcpPath(PathString path, string endpointPath) =>
        path.StartsWithSegments(endpointPath.TrimEnd('/'), StringComparison.OrdinalIgnoreCase);
}