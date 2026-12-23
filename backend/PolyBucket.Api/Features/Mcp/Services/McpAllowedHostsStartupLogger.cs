using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;
using PolyBucket.Api.Settings;

namespace PolyBucket.Api.Features.Mcp.Services;

public sealed class McpAllowedHostsStartupLogger(
    IOptions<McpSettings> mcpSettings,
    ILogger<McpAllowedHostsStartupLogger> logger) : IHostedService
{
    public Task StartAsync(CancellationToken cancellationToken)
    {
        var settings = mcpSettings.Value;
        if (!settings.Enabled || settings.NormalizedAllowedHosts.Length == 0)
        {
            return Task.CompletedTask;
        }

        logger.LogInformation(
            "MCP host validation is enabled for hosts: {AllowedHosts}",
            string.Join(", ", settings.NormalizedAllowedHosts));

        if (settings.EffectiveCorsOrigins.Length > 0)
        {
            logger.LogInformation(
                "MCP CORS is limited to origins: {CorsOrigins}",
                string.Join(", ", settings.EffectiveCorsOrigins));
        }

        return Task.CompletedTask;
    }

    public Task StopAsync(CancellationToken cancellationToken) => Task.CompletedTask;
}