using System;
using System.Collections.Generic;
using System.Threading;
using System.Threading.Tasks;
using Moq;
using PolyBucket.Api.Common;
using PolyBucket.Api.Features.ModelModeration.Domain;
using PolyBucket.Api.Features.ModelModeration.RejectModel.Domain;
using PolyBucket.Api.Features.ModelModeration.RejectModel.Repository;
using PolyBucket.Api.Features.Notifications.Domain;
using PolyBucket.Api.Features.SystemSettings.Services;
using PolyBucket.Database.Entities.Models;
using PolyBucket.Database.Entities.Models.Enums;
using Shouldly;
using Xunit;

namespace PolyBucket.Api.Tests.Features.ModelModeration.RejectModel;

public class RejectModelServiceTests
{
    private readonly Mock<IRejectModelRepository> _repository = new();
    private readonly Mock<IModerationAuditLogWriter> _audit = new();
    private readonly Mock<INotificationPublisher> _publisher = new();
    private readonly Mock<ISiteModelAdvancedPolicy> _policy = new();

    public RejectModelServiceTests()
    {
        _repository.Setup(repository => repository.SaveAsync(It.IsAny<CancellationToken>())).Returns(Task.CompletedTask);
        _audit.Setup(audit => audit.WriteAsync(
            It.IsAny<Guid>(),
            It.IsAny<Guid>(),
            It.IsAny<ModerationAction>(),
            It.IsAny<string?>(),
            It.IsAny<string?>(),
            It.IsAny<string?>(),
            It.IsAny<string?>(),
            It.IsAny<string?>(),
            It.IsAny<CancellationToken>())).Returns(Task.CompletedTask);
        _publisher.Setup(publisher => publisher.PublishAsync(It.IsAny<NotificationRequest>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync(true);
    }

    [Fact(DisplayName = "When model rejection is disabled, the service refuses the request.")]
    public async Task RejectAsync_WhenRejectionDisabled_ThrowsUnauthorized()
    {
        // Arrange
        UsePolicy(enabled: false, requireReason: true);
        var service = CreateService();

        // Act
        var act = () => service.RejectAsync(Guid.NewGuid(), Guid.NewGuid(), "reason", null, null);

        // Assert
        await act.ShouldThrowAsync<UnauthorizedAccessException>();
        _repository.Verify(repository => repository.GetModelAsync(It.IsAny<Guid>(), It.IsAny<CancellationToken>()), Times.Never);
        _publisher.Verify(publisher => publisher.PublishAsync(It.IsAny<NotificationRequest>(), It.IsAny<CancellationToken>()), Times.Never);
    }

    [Theory(DisplayName = "When a reason is required, a blank reason is rejected.")]
    [InlineData(null)]
    [InlineData("")]
    [InlineData("   ")]
    public async Task RejectAsync_WhenReasonRequiredAndBlank_ThrowsArgumentException(string? reason)
    {
        // Arrange
        UsePolicy(enabled: true, requireReason: true);
        var service = CreateService();

        // Act
        var act = () => service.RejectAsync(Guid.NewGuid(), Guid.NewGuid(), reason, null, null);

        // Assert
        await act.ShouldThrowAsync<ArgumentException>();
        _repository.Verify(repository => repository.GetModelAsync(It.IsAny<Guid>(), It.IsAny<CancellationToken>()), Times.Never);
    }

    [Fact(DisplayName = "When the model is missing, the service throws not found.")]
    public async Task RejectAsync_WhenModelMissing_ThrowsNotFound()
    {
        // Arrange
        var modelId = Guid.NewGuid();
        UsePolicy(enabled: true, requireReason: false);
        _repository.Setup(repository => repository.GetModelAsync(modelId, It.IsAny<CancellationToken>()))
            .ReturnsAsync((Model?)null);
        var service = CreateService();

        // Act
        var act = () => service.RejectAsync(modelId, Guid.NewGuid(), null, null, null);

        // Assert
        await act.ShouldThrowAsync<NotFoundException>();
        _publisher.Verify(publisher => publisher.PublishAsync(It.IsAny<NotificationRequest>(), It.IsAny<CancellationToken>()), Times.Never);
        _repository.Verify(repository => repository.SaveAsync(It.IsAny<CancellationToken>()), Times.Never);
    }

    [Fact(DisplayName = "When the moderation record is missing, the service throws conflict.")]
    public async Task RejectAsync_WhenRecordMissing_ThrowsConflict()
    {
        // Arrange
        var modelId = Guid.NewGuid();
        UsePolicy(enabled: true, requireReason: false);
        _repository.Setup(repository => repository.GetModelAsync(modelId, It.IsAny<CancellationToken>()))
            .ReturnsAsync(new Model { Id = modelId });
        _repository.Setup(repository => repository.GetModerationRecordAsync(modelId, It.IsAny<CancellationToken>()))
            .ReturnsAsync((ModelModerationRecord?)null);
        var service = CreateService();

        // Act
        var act = () => service.RejectAsync(modelId, Guid.NewGuid(), null, null, null);

        // Assert
        await act.ShouldThrowAsync<ConflictException>();
        _audit.Verify(audit => audit.WriteAsync(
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

    [Fact(DisplayName = "When the model is not pending, the service throws conflict.")]
    public async Task RejectAsync_WhenNotPending_ThrowsConflict()
    {
        // Arrange
        var modelId = Guid.NewGuid();
        UsePolicy(enabled: true, requireReason: false);
        _repository.Setup(repository => repository.GetModelAsync(modelId, It.IsAny<CancellationToken>()))
            .ReturnsAsync(new Model { Id = modelId });
        _repository.Setup(repository => repository.GetModerationRecordAsync(modelId, It.IsAny<CancellationToken>()))
            .ReturnsAsync(new ModelModerationRecord { Status = ModelModerationStatus.Approved });
        var service = CreateService();

        // Act
        var act = () => service.RejectAsync(modelId, Guid.NewGuid(), null, null, null);

        // Assert
        await act.ShouldThrowAsync<ConflictException>();
        _repository.Verify(repository => repository.SaveAsync(It.IsAny<CancellationToken>()), Times.Never);
    }

    [Fact(DisplayName = "When a pending model is rejected, the record, notice, and audit are stored.")]
    public async Task RejectAsync_WhenPending_RejectsAndNotifiesBeforeSave()
    {
        // Arrange
        var modelId = Guid.NewGuid();
        var authorId = Guid.NewGuid();
        var moderatorId = Guid.NewGuid();
        var model = new Model
        {
            Id = modelId,
            Name = "Benchy",
            AuthorId = authorId,
            IsPublic = true,
            Privacy = PrivacySettings.Public
        };
        var record = new ModelModerationRecord { ModelId = modelId, Status = ModelModerationStatus.Pending };
        var calls = new List<string>();
        UsePolicy(enabled: true, requireReason: true);
        _repository.Setup(repository => repository.GetModelAsync(modelId, It.IsAny<CancellationToken>())).ReturnsAsync(model);
        _repository.Setup(repository => repository.GetModerationRecordAsync(modelId, It.IsAny<CancellationToken>())).ReturnsAsync(record);
        _repository.Setup(repository => repository.SaveAsync(It.IsAny<CancellationToken>()))
            .Callback(() => calls.Add("save"))
            .Returns(Task.CompletedTask);
        NotificationRequest? published = null;
        _publisher.Setup(publisher => publisher.PublishAsync(It.IsAny<NotificationRequest>(), It.IsAny<CancellationToken>()))
            .Callback<NotificationRequest, CancellationToken>((request, _) =>
            {
                published = request;
                calls.Add("publish");
            })
            .ReturnsAsync(true);
        var service = CreateService();

        // Act
        await service.RejectAsync(modelId, moderatorId, "  broken mesh  ", "127.0.0.1", "test-agent");

        // Assert
        record.Status.ShouldBe(ModelModerationStatus.Rejected);
        record.ReviewedByUserId.ShouldBe(moderatorId);
        record.RejectionReason.ShouldBe("  broken mesh  ");
        model.IsPublic.ShouldBeFalse();
        published.ShouldNotBeNull();
        published.Type.ShouldBe(NotificationType.ModelRejected);
        published.RecipientUserId.ShouldBe(authorId);
        published.Message.ShouldContain("Reason: broken mesh");
        calls.ShouldBe(new[] { "publish", "save" });
        _audit.Verify(audit => audit.WriteAsync(
            modelId,
            moderatorId,
            ModerationAction.Reject,
            It.Is<string?>(value => value != null && value.Contains("\"Status\":0")),
            It.Is<string?>(value => value != null && value.Contains("broken mesh")),
            "  broken mesh  ",
            "127.0.0.1",
            "test-agent",
            It.IsAny<CancellationToken>()), Times.Once);
    }

    [Theory(DisplayName = "When a reason is optional, a blank reason is stored and the notice omits the reason.")]
    [InlineData(null)]
    [InlineData("   ")]
    public async Task RejectAsync_WhenReasonOptionalAndBlank_OmitsReasonFromNotice(string? reason)
    {
        // Arrange
        var modelId = Guid.NewGuid();
        var model = new Model { Id = modelId, Name = "Benchy", AuthorId = Guid.NewGuid(), IsPublic = true };
        var record = new ModelModerationRecord { ModelId = modelId, Status = ModelModerationStatus.Pending };
        UsePolicy(enabled: true, requireReason: false);
        _repository.Setup(repository => repository.GetModelAsync(modelId, It.IsAny<CancellationToken>())).ReturnsAsync(model);
        _repository.Setup(repository => repository.GetModerationRecordAsync(modelId, It.IsAny<CancellationToken>())).ReturnsAsync(record);
        NotificationRequest? published = null;
        _publisher.Setup(publisher => publisher.PublishAsync(It.IsAny<NotificationRequest>(), It.IsAny<CancellationToken>()))
            .Callback<NotificationRequest, CancellationToken>((request, _) => published = request)
            .ReturnsAsync(true);
        var service = CreateService();

        // Act
        await service.RejectAsync(modelId, Guid.NewGuid(), reason, null, null);

        // Assert
        record.Status.ShouldBe(ModelModerationStatus.Rejected);
        record.RejectionReason.ShouldBe(reason);
        published.ShouldNotBeNull();
        published.Message.ShouldNotContain("Reason:");
        _repository.Verify(repository => repository.SaveAsync(It.IsAny<CancellationToken>()), Times.Once);
    }

    private void UsePolicy(bool enabled, bool requireReason)
    {
        _policy.Setup(policy => policy.GetSnapshotAsync(It.IsAny<CancellationToken>()))
            .ReturnsAsync(new SiteModelAdvancedPolicySnapshot(
                EnableModelImport: false,
                EnableModelAnalytics: false,
                EnableModelReporting: false,
                RequireReportDetails: false,
                EnableModelRejection: enabled,
                RequireRejectionReason: requireReason,
                EnableModelDeletion: false,
                EnableModelSharing: false));
    }

    private RejectModelService CreateService() =>
        new(_repository.Object, _audit.Object, _publisher.Object, _policy.Object);
}
