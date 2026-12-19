using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Options;
using PolyBucket.Api.Features.SystemSettings.Domain;
using PolyBucket.Api.Settings;
using PolyBucket.Database.Entities.SystemSettings;
using PolyBucket.Database.Persistence;

namespace PolyBucket.Api.Features.SystemSettings.Services;

public sealed class McpPortalSettingsService(
    PolyBucketDbContext context,
    IOptions<McpSettings> mcpSettings) : IMcpPortalSettingsService
{
    public async Task<McpPortalSettings> GetAsync(CancellationToken cancellationToken = default)
    {
        var deployment = mcpSettings.Value;
        var deploymentEnabled = deployment.Enabled;
        var endpointPath = string.IsNullOrWhiteSpace(deployment.EndpointPath)
            ? "/mcp"
            : deployment.EndpointPath.TrimEnd('/');

        var stored = await ReadStoredEnabledAsync(cancellationToken);
        var enabled = deploymentEnabled && (stored is null or true);

        return new McpPortalSettings
        {
            DeploymentEnabled = deploymentEnabled,
            Enabled = enabled,
            EndpointPath = endpointPath,
            CanToggle = deploymentEnabled
        };
    }

    public async Task<UpdateMcpPortalSettingsResult> UpdateAsync(
        UpdateMcpPortalSettingsCommand command,
        CancellationToken cancellationToken = default)
    {
        if (!mcpSettings.Value.Enabled)
        {
            return UpdateMcpPortalSettingsResult.DeploymentDisabled;
        }

        var existing = await context.SystemSettings
            .FirstOrDefaultAsync(s => s.Key == SystemSettingKeys.McpEnabled, cancellationToken);

        if (existing is null)
        {
            context.SystemSettings.Add(new SystemSetting
            {
                Key = SystemSettingKeys.McpEnabled,
                Value = command.Enabled.ToString().ToLowerInvariant()
            });
        }
        else
        {
            existing.Value = command.Enabled.ToString().ToLowerInvariant();
        }

        await context.SaveChangesAsync(cancellationToken);
        return UpdateMcpPortalSettingsResult.Success;
    }

    public async Task<bool> IsPortalEnabledForRequestsAsync(CancellationToken cancellationToken = default)
    {
        if (!mcpSettings.Value.Enabled)
        {
            return false;
        }

        var stored = await ReadStoredEnabledAsync(cancellationToken);
        return stored is null or true;
    }

    private async Task<bool?> ReadStoredEnabledAsync(CancellationToken cancellationToken)
    {
        var row = await context.SystemSettings.AsNoTracking()
            .FirstOrDefaultAsync(s => s.Key == SystemSettingKeys.McpEnabled, cancellationToken);

        if (row is null)
        {
            return null;
        }

        return bool.TryParse(row.Value, out var parsed) && parsed;
    }
}