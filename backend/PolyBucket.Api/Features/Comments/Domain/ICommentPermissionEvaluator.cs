using System;
using System.Threading;
using System.Threading.Tasks;
using PolyBucket.Api.Features.ACL.Domain;
using PolyBucket.Api.Features.ACL.Services;

namespace PolyBucket.Api.Features.Comments.Domain;

public interface ICommentPermissionEvaluator
{
    Task<bool> CanModerateCommentsAsync(Guid? userId, CancellationToken cancellationToken = default);

    Task<bool> CanEditAnyCommentAsync(Guid? userId, CancellationToken cancellationToken = default);

    Task<bool> CanDeleteAnyCommentAsync(Guid? userId, CancellationToken cancellationToken = default);
}

public class CommentPermissionEvaluator(IPermissionService permissionService) : ICommentPermissionEvaluator
{
    public async Task<bool> CanModerateCommentsAsync(Guid? userId, CancellationToken cancellationToken = default)
    {
        if (!userId.HasValue)
        {
            return false;
        }

        return await permissionService.HasPermissionAsync(userId.Value, PermissionConstants.MODERATION_MODERATE_COMMENTS);
    }

    public async Task<bool> CanEditAnyCommentAsync(Guid? userId, CancellationToken cancellationToken = default)
    {
        if (!userId.HasValue)
        {
            return false;
        }

        return await permissionService.HasPermissionAsync(userId.Value, PermissionConstants.COMMENT_EDIT_ANY);
    }

    public async Task<bool> CanDeleteAnyCommentAsync(Guid? userId, CancellationToken cancellationToken = default)
    {
        if (!userId.HasValue)
        {
            return false;
        }

        return await permissionService.HasPermissionAsync(userId.Value, PermissionConstants.COMMENT_DELETE_ANY);
    }
}