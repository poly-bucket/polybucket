using PolyBucket.Api.Features.ACL.Services;
using PolyBucket.Database.Entities.Collections.Enums;
using PolyBucket.Database.Entities.Comments;
using PolyBucket.Database.Entities.Models.Enums;

namespace PolyBucket.Api.Features.Comments.Domain;

public class CommentTargetAccessEvaluator(
    ICommentTargetAccessRepository repository,
    IPermissionService permissionService) : ICommentTargetAccessEvaluator
{
    public async Task<bool> CanAccessTargetAsync(CommentTarget target, Guid? callerUserId, CancellationToken cancellationToken = default)
    {
        if (!callerUserId.HasValue)
        {
            return false;
        }

        return target.TargetType switch
        {
            CommentTargetType.Model => await CanAccessModelAsync(target.TargetId, callerUserId.Value, cancellationToken),
            CommentTargetType.Collection => await CanAccessCollectionAsync(target.TargetId, callerUserId.Value, cancellationToken),
            CommentTargetType.UserProfile => await CanAccessUserProfileAsync(target.TargetId, callerUserId.Value, cancellationToken),
            _ => false
        };
    }

    public async Task<bool> CanAccessCommentAsync(Guid commentId, Guid? callerUserId, CancellationToken cancellationToken = default)
    {
        if (!callerUserId.HasValue)
        {
            return false;
        }

        var snapshot = await repository.GetCommentTargetAsync(commentId, cancellationToken);
        if (snapshot == null)
        {
            return false;
        }

        return await CanAccessTargetAsync(
            new CommentTarget { TargetId = snapshot.TargetId, TargetType = snapshot.TargetType },
            callerUserId,
            cancellationToken);
    }

    private async Task<bool> CanAccessModelAsync(Guid modelId, Guid callerUserId, CancellationToken cancellationToken)
    {
        var model = await repository.GetModelAsync(modelId, cancellationToken);
        if (model == null)
        {
            return false;
        }

        if (model.Privacy == PrivacySettings.Public && model.IsPublic)
        {
            return true;
        }

        if (model.AuthorId == callerUserId)
        {
            return true;
        }

        if (await IsAdminOrModeratorAsync(callerUserId, cancellationToken))
        {
            return true;
        }

        if (model.Privacy == PrivacySettings.Private)
        {
            return false;
        }

        if (model.Privacy == PrivacySettings.Unlisted)
        {
            return true;
        }

        return false;
    }

    private async Task<bool> CanAccessCollectionAsync(Guid collectionId, Guid callerUserId, CancellationToken cancellationToken)
    {
        var collection = await repository.GetCollectionAsync(collectionId, cancellationToken);
        if (collection == null)
        {
            return false;
        }

        var isOwner = collection.OwnerId == callerUserId;

        if (collection.Visibility == CollectionVisibility.Public)
        {
            return true;
        }

        if (collection.Visibility == CollectionVisibility.Private)
        {
            return isOwner;
        }

        if (collection.Visibility == CollectionVisibility.Unlisted)
        {
            if (isOwner)
            {
                return true;
            }

            if (collection.HasPassword)
            {
                return false;
            }

            return true;
        }

        return false;
    }

    private async Task<bool> CanAccessUserProfileAsync(Guid profileUserId, Guid callerUserId, CancellationToken cancellationToken)
    {
        var user = await repository.GetUserAsync(profileUserId, cancellationToken);
        if (user == null)
        {
            return false;
        }

        if (user.IsProfilePublic)
        {
            return true;
        }

        if (profileUserId == callerUserId)
        {
            return true;
        }

        return await permissionService.IsAdminAsync(callerUserId);
    }

    private async Task<bool> IsAdminOrModeratorAsync(Guid userId, CancellationToken cancellationToken)
    {
        if (await permissionService.IsAdminAsync(userId))
        {
            return true;
        }

        var userRole = await permissionService.GetUserRoleAsync(userId);
        return userRole?.Name.Equals("Moderator", StringComparison.OrdinalIgnoreCase) == true;
    }
}