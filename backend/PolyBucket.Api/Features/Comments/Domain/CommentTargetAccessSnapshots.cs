using PolyBucket.Database.Entities.Collections.Enums;
using PolyBucket.Database.Entities.Comments;
using PolyBucket.Database.Entities.Models.Enums;

namespace PolyBucket.Api.Features.Comments.Domain;

public sealed record CommentTargetModelSnapshot(Guid AuthorId, PrivacySettings Privacy, bool IsPublic);

public sealed record CommentTargetCollectionSnapshot(Guid OwnerId, CollectionVisibility Visibility, bool HasPassword);

public sealed record CommentTargetUserSnapshot(bool IsProfilePublic);

public sealed record CommentTargetCommentSnapshot(Guid TargetId, CommentTargetType TargetType);

public static class CommentTargetAccessMessages
{
    public const string TargetNotFound = "Target not found";
}