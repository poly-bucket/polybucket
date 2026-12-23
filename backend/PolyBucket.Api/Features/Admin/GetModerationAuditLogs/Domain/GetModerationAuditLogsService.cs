using PolyBucket.Api.Features.ACL.Domain;
using PolyBucket.Api.Features.ACL.Services;
using PolyBucket.Api.Features.Admin.GetModerationAuditLogs.Http;
using PolyBucket.Api.Features.Admin.GetModerationAuditLogs.Repository;

namespace PolyBucket.Api.Features.Admin.GetModerationAuditLogs.Domain;

public interface IGetModerationAuditLogsService
{
    Task<ModerationAuditResponseDto?> GetAuditLogsAsync(Guid currentUserId, GetModerationAuditLogsQuery query, CancellationToken cancellationToken = default);
}

public class GetModerationAuditLogsService(
    IGetModerationAuditLogsRepository repository,
    IPermissionService permissionService) : IGetModerationAuditLogsService
{
    public async Task<ModerationAuditResponseDto?> GetAuditLogsAsync(
        Guid currentUserId,
        GetModerationAuditLogsQuery query,
        CancellationToken cancellationToken = default)
    {
        if (!await permissionService.HasPermissionAsync(currentUserId, PermissionConstants.MODERATION_VIEW_AUDIT_LOG))
        {
            return null;
        }

        return await repository.GetAuditLogsAsync(query, cancellationToken);
    }
}