namespace PolyBucket.Api.Features.SystemSettings.Services;

public interface IMcpPortalSettingsService
{
    Task<McpPortalSettings> GetAsync(CancellationToken cancellationToken = default);

    Task<UpdateMcpPortalSettingsResult> UpdateAsync(
        UpdateMcpPortalSettingsCommand command,
        CancellationToken cancellationToken = default);

    Task<bool> IsPortalEnabledForRequestsAsync(CancellationToken cancellationToken = default);
}

public enum UpdateMcpPortalSettingsResult
{
    Success,
    DeploymentDisabled
}