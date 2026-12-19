using PolyBucket.Api.Features.SystemSettings.Services;

namespace PolyBucket.Api.Features.SystemSettings.UpdateMcpSettings.Domain;

public interface IUpdateMcpSettingsService
{
    Task<UpdateMcpPortalSettingsResult> UpdateMcpSettingsAsync(
        UpdateMcpPortalSettingsCommand command,
        CancellationToken cancellationToken = default);
}