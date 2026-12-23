using PolyBucket.Api.Features.ACL.Domain;
using PolyBucket.Api.Features.ACL.Services;

namespace PolyBucket.Api.Features.Models.Domain;

public static class ModelPrivateAccess
{
    public static Task<bool> CanViewPrivateModelContentAsync(
        IPermissionService permissionService,
        Guid userId,
        Guid modelAuthorId,
        CancellationToken cancellationToken = default)
    {
        if (modelAuthorId == userId)
        {
            return Task.FromResult(true);
        }

        return permissionService.HasPermissionAsync(userId, PermissionConstants.MODEL_VIEW_PRIVATE);
    }
}