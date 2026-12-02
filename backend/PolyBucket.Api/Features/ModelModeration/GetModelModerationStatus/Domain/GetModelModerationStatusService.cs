using PolyBucket.Api.Features.ACL.Services;
using PolyBucket.Api.Features.ModelModeration.GetModelModerationStatus.Repository;
using System;
using System.Threading;
using System.Threading.Tasks;

namespace PolyBucket.Api.Features.ModelModeration.GetModelModerationStatus.Domain;

public class GetModelModerationStatusService(
    IGetModelModerationStatusRepository repository,
    IPermissionService permissionService) : IGetModelModerationStatusService
{
    private readonly IGetModelModerationStatusRepository _repository = repository;
    private readonly IPermissionService _permissionService = permissionService;

    public async Task<GetModelModerationStatusResult> GetAsync(
        Guid modelId,
        Guid callerId,
        CancellationToken cancellationToken = default)
    {
        var authorId = await _repository.GetAuthorIdAsync(modelId, cancellationToken);
        if (authorId == null)
        {
            return GetModelModerationStatusResult.NotFound();
        }

        if (authorId != callerId && !await CanViewReviewStatusAsync(callerId))
        {
            return GetModelModerationStatusResult.Forbidden();
        }

        var snapshot = await _repository.GetSnapshotAsync(modelId, cancellationToken);
        return GetModelModerationStatusResult.Success(snapshot);
    }

    private async Task<bool> CanViewReviewStatusAsync(Guid callerId)
    {
        if (await _permissionService.IsAdminAsync(callerId))
        {
            return true;
        }

        var role = await _permissionService.GetUserRoleAsync(callerId);
        return role?.Name.Equals("Moderator", StringComparison.OrdinalIgnoreCase) == true;
    }
}
