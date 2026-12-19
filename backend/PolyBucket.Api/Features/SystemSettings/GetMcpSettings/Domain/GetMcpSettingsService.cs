using PolyBucket.Api.Features.SystemSettings.Services;

namespace PolyBucket.Api.Features.SystemSettings.GetMcpSettings.Domain;

public sealed class GetMcpSettingsService(IMcpPortalSettingsService portalSettings) : IGetMcpSettingsService
{
    public Task<McpPortalSettings> GetMcpSettingsAsync(CancellationToken cancellationToken = default) =>
        portalSettings.GetAsync(cancellationToken);
}