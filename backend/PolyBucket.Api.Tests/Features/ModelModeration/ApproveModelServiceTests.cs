using Moq;
using PolyBucket.Api.Common;
using PolyBucket.Database.Entities.Models;
using PolyBucket.Database.Entities.Models.Enums;
using PolyBucket.Api.Features.ModelModeration.ApproveModel.Domain;
using PolyBucket.Api.Features.ModelModeration.ApproveModel.Repository;
using PolyBucket.Api.Features.ModelModeration.Domain;
using PolyBucket.Api.Features.Notifications.Domain;
using Shouldly;
using System;
using System.Threading;
using System.Threading.Tasks;
using Xunit;

namespace PolyBucket.Api.Tests.Features.ModelModeration;

public class ApproveModelServiceTests
{
    [Fact]
    public async Task ApproveAsync_WhenModelPending_SetsApprovedAndPublic()
    {
        // Arrange
        var modelId = Guid.NewGuid();
        var moderatorId = Guid.NewGuid();
        var model = new Model
        {
            Id = modelId,
            Privacy = PrivacySettings.Public,
            IsPublic = false
        };
        var record = new ModelModerationRecord
        {
            ModelId = modelId,
            Status = ModelModerationStatus.Pending
        };

        var repository = new Mock<IApproveModelRepository>();
        repository.Setup(r => r.GetModelAsync(modelId, It.IsAny<CancellationToken>())).ReturnsAsync(model);
        repository.Setup(r => r.GetModerationRecordAsync(modelId, It.IsAny<CancellationToken>())).ReturnsAsync(record);
        repository.Setup(r => r.SaveAsync(It.IsAny<CancellationToken>())).Returns(Task.CompletedTask);

        var audit = new Mock<IModerationAuditLogWriter>();
        audit.Setup(a => a.WriteAsync(
            modelId,
            moderatorId,
            ModerationAction.Approve,
            It.IsAny<string?>(),
            It.IsAny<string?>(),
            null,
            null,
            null,
            It.IsAny<CancellationToken>())).Returns(Task.CompletedTask);

        var service = new ApproveModelService(repository.Object, audit.Object, Mock.Of<INotificationPublisher>());

        // Act
        await service.ApproveAsync(modelId, moderatorId, null, null);

        // Assert
        record.Status.ShouldBe(ModelModerationStatus.Approved);
        model.IsPublic.ShouldBeTrue();
        repository.Verify(r => r.SaveAsync(It.IsAny<CancellationToken>()), Times.Once);
    }

    [Fact]
    public async Task ApproveAsync_WhenModelPending_NotifiesAuthorBeforeSaving()
    {
        // Arrange
        var modelId = Guid.NewGuid();
        var authorId = Guid.NewGuid();
        var moderatorId = Guid.NewGuid();
        var model = new Model { Id = modelId, Name = "Benchy", AuthorId = authorId, Privacy = PrivacySettings.Public };
        var record = new ModelModerationRecord { ModelId = modelId, Status = ModelModerationStatus.Pending };
        var calls = new System.Collections.Generic.List<string>();

        var repository = new Mock<IApproveModelRepository>();
        repository.Setup(r => r.GetModelAsync(modelId, It.IsAny<CancellationToken>())).ReturnsAsync(model);
        repository.Setup(r => r.GetModerationRecordAsync(modelId, It.IsAny<CancellationToken>())).ReturnsAsync(record);
        repository.Setup(r => r.SaveAsync(It.IsAny<CancellationToken>())).Callback(() => calls.Add("save")).Returns(Task.CompletedTask);

        NotificationRequest? published = null;
        var publisher = new Mock<INotificationPublisher>();
        publisher.Setup(p => p.PublishAsync(It.IsAny<NotificationRequest>(), It.IsAny<CancellationToken>()))
            .Callback<NotificationRequest, CancellationToken>((r, _) => { published = r; calls.Add("publish"); })
            .ReturnsAsync(true);

        var service = new ApproveModelService(repository.Object, Mock.Of<IModerationAuditLogWriter>(), publisher.Object);

        // Act
        await service.ApproveAsync(modelId, moderatorId, null, null);

        // Assert
        published.ShouldNotBeNull();
        published.RecipientUserId.ShouldBe(authorId);
        published.ActorUserId.ShouldBe(moderatorId);
        published.Type.ShouldBe(NotificationType.ModelApproved);
        published.ActionUrl.ShouldBe($"/models/{modelId}");
        published.Message.ShouldContain("Benchy");
        calls.ShouldBe(new[] { "publish", "save" });
    }

    [Fact]
    public async Task ApproveAsync_WhenNotPending_ThrowsConflict()
    {
        // Arrange
        var modelId = Guid.NewGuid();
        var repository = new Mock<IApproveModelRepository>();
        repository.Setup(r => r.GetModelAsync(modelId, It.IsAny<CancellationToken>()))
            .ReturnsAsync(new Model { Id = modelId });
        repository.Setup(r => r.GetModerationRecordAsync(modelId, It.IsAny<CancellationToken>()))
            .ReturnsAsync(new ModelModerationRecord { Status = ModelModerationStatus.Approved });
        var publisher = new Mock<INotificationPublisher>();

        var service = new ApproveModelService(repository.Object, Mock.Of<IModerationAuditLogWriter>(), publisher.Object);

        // Act
        var act = () => service.ApproveAsync(modelId, Guid.NewGuid(), null, null);

        // Assert
        await act.ShouldThrowAsync<ConflictException>();
        publisher.Verify(p => p.PublishAsync(It.IsAny<NotificationRequest>(), It.IsAny<CancellationToken>()), Times.Never);
    }

    [Fact(DisplayName = "When the model is missing, approval throws not found.")]
    public async Task ApproveAsync_WhenModelMissing_ThrowsNotFound()
    {
        // Arrange
        var modelId = Guid.NewGuid();
        var repository = new Mock<IApproveModelRepository>();
        repository.Setup(r => r.GetModelAsync(modelId, It.IsAny<CancellationToken>())).ReturnsAsync((Model?)null);
        var audit = new Mock<IModerationAuditLogWriter>();
        var service = new ApproveModelService(repository.Object, audit.Object, Mock.Of<INotificationPublisher>());

        // Act
        var act = () => service.ApproveAsync(modelId, Guid.NewGuid(), null, null);

        // Assert
        await act.ShouldThrowAsync<NotFoundException>();
        repository.Verify(r => r.GetModerationRecordAsync(It.IsAny<Guid>(), It.IsAny<CancellationToken>()), Times.Never);
        audit.Verify(a => a.WriteAsync(
            It.IsAny<Guid>(),
            It.IsAny<Guid>(),
            It.IsAny<ModerationAction>(),
            It.IsAny<string?>(),
            It.IsAny<string?>(),
            It.IsAny<string?>(),
            It.IsAny<string?>(),
            It.IsAny<string?>(),
            It.IsAny<CancellationToken>()), Times.Never);
    }

    [Fact(DisplayName = "When the moderation record is missing, approval throws conflict.")]
    public async Task ApproveAsync_WhenRecordMissing_ThrowsConflict()
    {
        // Arrange
        var modelId = Guid.NewGuid();
        var repository = new Mock<IApproveModelRepository>();
        repository.Setup(r => r.GetModelAsync(modelId, It.IsAny<CancellationToken>()))
            .ReturnsAsync(new Model { Id = modelId });
        repository.Setup(r => r.GetModerationRecordAsync(modelId, It.IsAny<CancellationToken>()))
            .ReturnsAsync((ModelModerationRecord?)null);
        var publisher = new Mock<INotificationPublisher>();
        var service = new ApproveModelService(repository.Object, Mock.Of<IModerationAuditLogWriter>(), publisher.Object);

        // Act
        var act = () => service.ApproveAsync(modelId, Guid.NewGuid(), null, null);

        // Assert
        await act.ShouldThrowAsync<ConflictException>();
        publisher.Verify(p => p.PublishAsync(It.IsAny<NotificationRequest>(), It.IsAny<CancellationToken>()), Times.Never);
        repository.Verify(r => r.SaveAsync(It.IsAny<CancellationToken>()), Times.Never);
    }

    [Fact(DisplayName = "When the model is private, approval leaves it hidden.")]
    public async Task ApproveAsync_WhenPrivate_StaysHidden()
    {
        // Arrange
        var (service, model, record) = PendingApproval(PrivacySettings.Private, isPublic: true);

        // Act
        await service.ApproveAsync(model.Id, Guid.NewGuid(), null, null);

        // Assert
        record.Status.ShouldBe(ModelModerationStatus.Approved);
        model.IsPublic.ShouldBeFalse();
    }

    [Theory(DisplayName = "When privacy is public or unlisted, approval publishes the model.")]
    [InlineData(PrivacySettings.Public)]
    [InlineData(PrivacySettings.Unlisted)]
    public async Task ApproveAsync_WhenNotPrivate_BecomesPublic(PrivacySettings privacy)
    {
        // Arrange
        var (service, model, record) = PendingApproval(privacy, isPublic: false);

        // Act
        await service.ApproveAsync(model.Id, Guid.NewGuid(), null, null);

        // Assert
        record.Status.ShouldBe(ModelModerationStatus.Approved);
        model.IsPublic.ShouldBeTrue();
    }

    [Fact(DisplayName = "When approval succeeds, the audit row stores the previous public flag and pending status.")]
    public async Task ApproveAsync_WhenPending_WritesPreviousState()
    {
        // Arrange
        var modelId = Guid.NewGuid();
        var moderatorId = Guid.NewGuid();
        var model = new Model { Id = modelId, Privacy = PrivacySettings.Public, IsPublic = false };
        var record = new ModelModerationRecord { ModelId = modelId, Status = ModelModerationStatus.Pending };
        var repository = new Mock<IApproveModelRepository>();
        repository.Setup(r => r.GetModelAsync(modelId, It.IsAny<CancellationToken>())).ReturnsAsync(model);
        repository.Setup(r => r.GetModerationRecordAsync(modelId, It.IsAny<CancellationToken>())).ReturnsAsync(record);
        repository.Setup(r => r.SaveAsync(It.IsAny<CancellationToken>())).Returns(Task.CompletedTask);
        var audit = new Mock<IModerationAuditLogWriter>();
        audit.Setup(a => a.WriteAsync(
            modelId,
            moderatorId,
            ModerationAction.Approve,
            It.IsAny<string?>(),
            It.IsAny<string?>(),
            null,
            null,
            null,
            It.IsAny<CancellationToken>())).Returns(Task.CompletedTask);
        var service = new ApproveModelService(repository.Object, audit.Object, Mock.Of<INotificationPublisher>());

        // Act
        await service.ApproveAsync(modelId, moderatorId, null, null);

        // Assert
        audit.Verify(a => a.WriteAsync(
            modelId,
            moderatorId,
            ModerationAction.Approve,
            It.Is<string?>(value => value != null && value.Contains("\"IsPublic\":false") && value.Contains("\"Status\":0")),
            It.Is<string?>(value => value != null && value.Contains("\"IsPublic\":true") && value.Contains("\"Status\":1")),
            null,
            null,
            null,
            It.IsAny<CancellationToken>()), Times.Once);
    }

    private static (ApproveModelService Service, Model Model, ModelModerationRecord Record) PendingApproval(
        PrivacySettings privacy,
        bool isPublic)
    {
        var model = new Model
        {
            Id = Guid.NewGuid(),
            Privacy = privacy,
            IsPublic = isPublic
        };
        var record = new ModelModerationRecord { ModelId = model.Id, Status = ModelModerationStatus.Pending };
        var repository = new Mock<IApproveModelRepository>();
        repository.Setup(r => r.GetModelAsync(model.Id, It.IsAny<CancellationToken>())).ReturnsAsync(model);
        repository.Setup(r => r.GetModerationRecordAsync(model.Id, It.IsAny<CancellationToken>())).ReturnsAsync(record);
        repository.Setup(r => r.SaveAsync(It.IsAny<CancellationToken>())).Returns(Task.CompletedTask);
        var service = new ApproveModelService(repository.Object, Mock.Of<IModerationAuditLogWriter>(), Mock.Of<INotificationPublisher>());
        return (service, model, record);
    }
}
