using PolyBucket.Database.Entities.Models;
using PolyBucket.Database.Entities.Models.Enums;
using PolyBucket.Api.Features.ModelModeration.Repository;
using PolyBucket.Api.Features.Notifications.Domain;
using System;
using System.Globalization;
using System.Threading;
using System.Threading.Tasks;

namespace PolyBucket.Api.Features.ModelModeration.Domain;

public class ModelModerationEnqueueService(
    IModelModerationPolicy policy,
    IModelModerationSettingsProvider settingsProvider,
    IModelModerationRecordRepository recordRepository,
    IModelQueueNotificationRecipientRepository recipientRepository,
    INotificationPublisher notificationPublisher,
    TimeProvider timeProvider) : IModelModerationEnqueueService
{
    private readonly IModelModerationPolicy _policy = policy;
    private readonly IModelModerationSettingsProvider _settingsProvider = settingsProvider;
    private readonly IModelModerationRecordRepository _recordRepository = recordRepository;
    private readonly IModelQueueNotificationRecipientRepository _recipientRepository = recipientRepository;
    private readonly INotificationPublisher _notificationPublisher = notificationPublisher;
    private readonly TimeProvider _timeProvider = timeProvider;

    public async Task ApplyModerationStateForNewModelAsync(Model model, Guid authorId, CancellationToken cancellationToken = default)
    {
        await ApplyAsync(model, authorId, cancellationToken);
    }

    public async Task ApplyModerationStateForPublicVisibilityChangeAsync(Model model, Guid authorId, CancellationToken cancellationToken = default)
    {
        var existing = await _recordRepository.GetByModelIdAsync(model.Id, cancellationToken);
        if (existing?.Status == ModelModerationStatus.Approved)
        {
            model.IsPublic = model.Privacy != PrivacySettings.Private;
            await _recordRepository.UpdateModelAsync(model, cancellationToken);
            await _recordRepository.SaveChangesAsync(cancellationToken);
            return;
        }

        if (existing?.Status == ModelModerationStatus.Pending)
        {
            model.IsPublic = false;
            await _recordRepository.UpdateModelAsync(model, cancellationToken);
            await _recordRepository.SaveChangesAsync(cancellationToken);
            return;
        }

        if (model.Privacy == PrivacySettings.Private)
        {
            return;
        }

        await ApplyAsync(model, authorId, cancellationToken);
    }

    private async Task ApplyAsync(Model model, Guid authorId, CancellationToken cancellationToken)
    {
        if (model.Privacy == PrivacySettings.Private)
        {
            return;
        }

        var settings = await _settingsProvider.GetSnapshotAsync(cancellationToken);
        var emailVerified = await _recordRepository.IsAuthorEmailVerifiedAsync(authorId, cancellationToken);
        var autoApprove = _policy.ShouldAutoApprove(settings, emailVerified);

        if (autoApprove)
        {
            model.IsPublic = model.Privacy != PrivacySettings.Private;
            await _recordRepository.UpdateModelAsync(model, cancellationToken);
            await _recordRepository.UpsertRecordAsync(new ModelModerationRecord
            {
                Id = Guid.NewGuid(),
                ModelId = model.Id,
                Status = ModelModerationStatus.Approved,
                SubmittedAt = DateTime.UtcNow,
                ReviewedAt = DateTime.UtcNow
            }, cancellationToken);
        }
        else
        {
            var submittedAt = _timeProvider.GetUtcNow().UtcDateTime;
            model.IsPublic = false;
            await _recordRepository.UpdateModelAsync(model, cancellationToken);
            await _recordRepository.UpsertRecordAsync(new ModelModerationRecord
            {
                Id = Guid.NewGuid(),
                ModelId = model.Id,
                Status = ModelModerationStatus.Pending,
                SubmittedAt = submittedAt
            }, cancellationToken);
            await NotifyQueueAsync(model, authorId, submittedAt, cancellationToken);
        }

        await _recordRepository.SaveChangesAsync(cancellationToken);
    }

    private async Task NotifyQueueAsync(Model model, Guid authorId, DateTime submittedAt, CancellationToken cancellationToken)
    {
        var recipients = await _recipientRepository.GetUserIdsWithQueuePermissionAsync(authorId, cancellationToken);
        var dedupeKey = $"model-pending:{model.Id}:{submittedAt.ToString("yyyyMMddHHmmss", CultureInfo.InvariantCulture)}";
        foreach (var recipientId in recipients)
        {
            if (recipientId == authorId)
            {
                continue;
            }

            await _notificationPublisher.PublishAsync(new NotificationRequest
            {
                RecipientUserId = recipientId,
                ActorUserId = authorId,
                Type = NotificationType.ModelPendingReview,
                Title = "Model pending review",
                Message = $"{NotificationRequest.ActorToken} submitted \"{model.Name}\" for review.",
                ActionUrl = "/moderation/models",
                RelatedEntityId = model.Id,
                RelatedEntityType = "Model",
                DedupeKey = dedupeKey,
                SendEmail = false
            }, cancellationToken);
        }
    }
}
