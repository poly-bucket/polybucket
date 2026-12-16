using System;

namespace PolyBucket.Api.Tests.Features.Notifications;

internal static class NotificationTestData
{
    public static Notification Add(
        PolyBucketDbContext db,
        Guid userId,
        string title,
        DateTime createdAt,
        bool isRead = false,
        DateTime? readAt = null,
        DateTime? deletedAt = null,
        DateTime? expiresAt = null,
        NotificationType type = NotificationType.ModelApproved,
        NotificationPriority priority = NotificationPriority.Normal,
        string message = "A notification.",
        string? actionUrl = null,
        Guid? relatedEntityId = null,
        string? relatedEntityType = null,
        string? metadata = null,
        string? dedupeKey = null,
        Guid? actorUserId = null,
        string? iconUrl = null)
    {
        var row = new Notification
        {
            Id = Guid.NewGuid(),
            UserId = userId,
            Title = title,
            Message = message,
            Type = type,
            Priority = priority,
            IsRead = isRead,
            ReadAt = readAt,
            ActionUrl = actionUrl,
            IconUrl = iconUrl,
            RelatedEntityId = relatedEntityId,
            RelatedEntityType = relatedEntityType,
            ExpiresAt = expiresAt,
            Metadata = metadata,
            ActorUserId = actorUserId,
            DedupeKey = dedupeKey,
            CreatedAt = createdAt,
            CreatedById = userId,
            UpdatedById = userId,
            DeletedAt = deletedAt,
            DeletedById = deletedAt.HasValue ? userId : null
        };
        db.Notifications.Add(row);
        return row;
    }
}
