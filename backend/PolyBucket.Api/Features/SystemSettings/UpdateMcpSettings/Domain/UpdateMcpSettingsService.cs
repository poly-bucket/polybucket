using PolyBucket.Api.Features.SystemSettings.Services;

namespace PolyBucket.Api.Features.SystemSettings.UpdateMcpSettings.Domain;

public sealed class UpdateMcpSettingsService(IMcpPortalSettingsService portalSettings) : IUpdateMcpSettingsService
{
    public Task<UpdateMcpPortalSettingsResult> UpdateMcpSettingsAsync(
        UpdateMcpPortalSettingsCommand command,
        CancellationToken cancellationToken = default) =>
        portalSettings.UpdateAsync(command, cancellationToken);
}