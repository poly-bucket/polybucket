using PolyBucket.Api.Features.SystemSettings.Services;

namespace PolyBucket.Api.Features.SystemSettings.GetMcpSettings.Domain;

public interface IGetMcpSettingsService
{
    Task<McpPortalSettings> GetMcpSettingsAsync(CancellationToken cancellationToken = default);
}