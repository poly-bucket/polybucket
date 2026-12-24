using PolyBucket.Database.Entities.Models;
using PolyBucket.Database.Entities.Models.Enums;

namespace PolyBucket.Api.Features.Collections.Domain;

public static class CollectionModelVisibility
{
    public static bool IsVisibleToViewer(Model? model, Guid? viewerUserId, bool canViewPrivateModels)
    {
        if (model == null || model.DeletedAt != null)
        {
            return false;
        }

        if (model.Privacy != PrivacySettings.Private)
        {
            return true;
        }

        if (viewerUserId.HasValue && model.AuthorId == viewerUserId.Value)
        {
            return true;
        }

        return canViewPrivateModels;
    }
}