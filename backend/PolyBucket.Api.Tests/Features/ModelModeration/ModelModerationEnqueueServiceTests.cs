using System;
using System.Collections.Generic;
using System.Threading;
using System.Threading.Tasks;
using Moq;
using PolyBucket.Api.Features.ModelModeration.Domain;
using PolyBucket.Api.Features.ModelModeration.Repository;
using PolyBucket.Api.Features.Notifications.Domain;
using PolyBucket.Database.Entities.Models;
using PolyBucket.Database.Entities.Models.Enums;
using Shouldly;
using Xunit;

namespace PolyBucket.Api.Tests.Features.ModelModeration;

public class ModelModerationEnqueueServiceTests
{
    private readonly Mock<IModelModerationPolicy> _policy = new();
    private readonly Mock<IModelModerationSettingsProvider> _settings = new();
    private readonly Mock<IModelModerationRecordRepository> _records = new();
    private readonly Mock<IModelQueueNotificationRecipientRepository> _recipients = new();
    private readonly Mock<INotificationPublisher> _publisher = new();
    private readonly FixedTimeProvider _clock = new(new DateTime(2026, 11, 30, 14, 0, 0, DateTimeKind.Utc));

    public ModelModerationEnqueueServiceTests()
    {
        _settings.Setup(s => s.GetSnapshotAsync(It.IsAny<CancellationToken>()))
            .ReturnsAsync(new ModelModerationSettingsSnapshot());
        _records.Setup(r => r.IsAuthorEmailVerifiedAsync(It.IsAny<Guid>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync(true);
        _records.Setup(r => r.UpdateModelAsync(It.IsAny<Model>(), It.IsAny<CancellationToken>()))
            .Returns(Task.CompletedTask);
        _records.Setup(r => r.UpsertRecordAsync(It.IsAny<ModelModerationRecord>(), It.IsAny<CancellationToken>()))
            .Returns(Task.CompletedTask);
        _records.Setup(r => r.SaveChangesAsync(It.IsAny<CancellationToken>()))
            .Returns(Task.CompletedTask);
        _publisher.Setup(p => p.PublishAsync(It.IsAny<NotificationRequest>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync(true);
    }

    [Fact(DisplayName = "When a model becomes pending, each queue reviewer is notified in the app before the record is saved.")]
    public async Task ApplyModerationStateForNewModel_WhenPending_PublishesInAppNotificationBeforeSave()
    {
        // Arrange
        var authorId = Guid.NewGuid();
        var reviewerId = Guid.NewGuid();
        var model = new Model { Id = Guid.NewGuid(), Name = "Benchy", Privacy = PrivacySettings.Public };
        _policy.Setup(p => p.ShouldAutoApprove(It.IsAny<ModelModerationSettingsSnapshot>(), true)).Returns(false);
        _recipients.Setup(r => r.GetUserIdsWithQueuePermissionAsync(authorId, It.IsAny<CancellationToken>()))
            .ReturnsAsync(new List<Guid> { reviewerId });
        var calls = new List<string>();
        _publisher.Setup(p => p.PublishAsync(It.IsAny<NotificationRequest>(), It.IsAny<CancellationToken>()))
            .Callback(() => calls.Add("publish"))
            .ReturnsAsync(true);
        _records.Setup(r => r.SaveChangesAsync(It.IsAny<CancellationToken>()))
            .Callback(() => calls.Add("save"))
            .Returns(Task.CompletedTask);
        var service = CreateService();

        // Act
        await service.ApplyModerationStateForNewModelAsync(model, authorId);

        // Assert
        calls.ShouldBe(new[] { "publish", "save" });
        _publisher.Verify(p => p.PublishAsync(It.Is<NotificationRequest>(request =>
            request.RecipientUserId == reviewerId
            && request.ActorUserId == authorId
            && request.Type == NotificationType.ModelPendingReview
            && request.Title == "Model pending review"
            && request.Message == "{actor} submitted \"Benchy\" for review."
            && request.ActionUrl == "/moderation/models"
            && request.RelatedEntityId == model.Id
            && request.RelatedEntityType == "Model"
            && request.DedupeKey == $"model-pending:{model.Id}:20261130140000"
            && request.SendEmail == false), It.IsAny<CancellationToken>()), Times.Once);
    }

    [Fact(DisplayName = "When a model is auto-approved, queue reviewers are not notified.")]
    public async Task ApplyModerationStateForNewModel_WhenAutoApproved_DoesNotNotify()
    {
        // Arrange
        var authorId = Guid.NewGuid();
        var model = new Model { Id = Guid.NewGuid(), Name = "Benchy", Privacy = PrivacySettings.Public };
        _policy.Setup(p => p.ShouldAutoApprove(It.IsAny<ModelModerationSettingsSnapshot>(), true)).Returns(true);
        var service = CreateService();

        // Act
        await service.ApplyModerationStateForNewModelAsync(model, authorId);

        // Assert
        _publisher.Verify(p => p.PublishAsync(It.IsAny<NotificationRequest>(), It.IsAny<CancellationToken>()), Times.Never);
        _recipients.Verify(r => r.GetUserIdsWithQueuePermissionAsync(It.IsAny<Guid>(), It.IsAny<CancellationToken>()), Times.Never);
    }

    [Fact(DisplayName = "When the submitter is also a queue reviewer, that person is not notified.")]
    public async Task ApplyModerationStateForNewModel_WhenSubmitterIsReviewer_SkipsSubmitter()
    {
        // Arrange
        var authorId = Guid.NewGuid();
        var reviewerId = Guid.NewGuid();
        var model = new Model { Id = Guid.NewGuid(), Name = "Benchy", Privacy = PrivacySettings.Public };
        _policy.Setup(p => p.ShouldAutoApprove(It.IsAny<ModelModerationSettingsSnapshot>(), true)).Returns(false);
        _recipients.Setup(r => r.GetUserIdsWithQueuePermissionAsync(authorId, It.IsAny<CancellationToken>()))
            .ReturnsAsync(new List<Guid> { authorId, reviewerId });
        var service = CreateService();

        // Act
        await service.ApplyModerationStateForNewModelAsync(model, authorId);

        // Assert
        _recipients.Verify(r => r.GetUserIdsWithQueuePermissionAsync(authorId, It.IsAny<CancellationToken>()), Times.Once);
        _publisher.Verify(p => p.PublishAsync(It.Is<NotificationRequest>(request => request.RecipientUserId == authorId), It.IsAny<CancellationToken>()), Times.Never);
        _publisher.Verify(p => p.PublishAsync(It.Is<NotificationRequest>(request => request.RecipientUserId == reviewerId && request.SendEmail == false), It.IsAny<CancellationToken>()), Times.Once);
    }

    [Fact(DisplayName = "When the same model becomes pending again, the dedupe key changes with the submission time.")]
    public async Task ApplyModerationStateForNewModel_WhenSubmittedAgain_UsesANewDedupeKey()
    {
        // Arrange
        var authorId = Guid.NewGuid();
        var reviewerId = Guid.NewGuid();
        var model = new Model { Id = Guid.NewGuid(), Name = "Benchy", Privacy = PrivacySettings.Public };
        _policy.Setup(p => p.ShouldAutoApprove(It.IsAny<ModelModerationSettingsSnapshot>(), true)).Returns(false);
        _recipients.Setup(r => r.GetUserIdsWithQueuePermissionAsync(authorId, It.IsAny<CancellationToken>()))
            .ReturnsAsync(new List<Guid> { reviewerId });
        var keys = new List<string?>();
        _publisher.Setup(p => p.PublishAsync(It.IsAny<NotificationRequest>(), It.IsAny<CancellationToken>()))
            .Callback<NotificationRequest, CancellationToken>((request, _) => keys.Add(request.DedupeKey))
            .ReturnsAsync(true);
        var service = CreateService();

        // Act
        await service.ApplyModerationStateForNewModelAsync(model, authorId);
        _clock.Advance(TimeSpan.FromSeconds(2));
        await service.ApplyModerationStateForNewModelAsync(model, authorId);

        // Assert
        keys.Count.ShouldBe(2);
        keys[0].ShouldBe($"model-pending:{model.Id}:20261130140000");
        keys[1].ShouldBe($"model-pending:{model.Id}:20261130140002");
        keys[0].ShouldNotBe(keys[1]);
    }

    private ModelModerationEnqueueService CreateService() =>
        new(_policy.Object, _settings.Object, _records.Object, _recipients.Object, _publisher.Object, _clock);

    private sealed class FixedTimeProvider(DateTime utcNow) : TimeProvider
    {
        private DateTime _utcNow = utcNow;

        public void Advance(TimeSpan by) => _utcNow = _utcNow.Add(by);

        public override DateTimeOffset GetUtcNow() => new(_utcNow, TimeSpan.Zero);
    }
}
