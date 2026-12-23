using System;
using System.Threading;
using System.Threading.Tasks;
using Moq;
using PolyBucket.Api.Features.Comments.Domain;
using PolyBucket.Api.Features.Comments.ReportComment.Domain;
using PolyBucket.Api.Features.Comments.ReportComment.Repository;
using PolyBucket.Api.Features.SystemSettings.Services;
using PolyBucket.Database.Entities.Reports;
using Shouldly;
using Xunit;

namespace PolyBucket.Api.Tests.Features.Comments.ReportComment.Domain;

public class ReportCommentServiceTests
{
    private readonly Mock<IReportCommentRepository> _repository = new();
    private readonly Mock<ISiteModelAdvancedPolicy> _policy = new();
    private readonly Mock<ICommentTargetAccessEvaluator> _targetAccess = new();

    public ReportCommentServiceTests()
    {
        _targetAccess.Setup(a => a.CanAccessCommentAsync(It.IsAny<Guid>(), It.IsAny<Guid?>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync(true);
    }

    private ReportCommentService CreateService() =>
        new(_repository.Object, _policy.Object, _targetAccess.Object);

    [Fact(DisplayName = "When reporting is disabled, the service refuses the report.")]
    public async Task ReportAsync_Disabled_Throws()
    {
        // Arrange
        _policy.Setup(p => p.GetSnapshotAsync(It.IsAny<CancellationToken>())).ReturnsAsync(Snapshot(false, true));
        var service = CreateService();

        // Act
        var act = () => service.ReportAsync(Guid.NewGuid(), Guid.NewGuid(), ReportReason.Spam, "spam", CancellationToken.None);

        // Assert
        var error = await Should.ThrowAsync<UnauthorizedAccessException>(act);
        error.Message.ShouldBe("Reporting is disabled on this site.");
        _repository.Verify(r => r.ReportCommentAsync(It.IsAny<Guid>(), It.IsAny<Guid>(), It.IsAny<ReportReason>(), It.IsAny<string>(), It.IsAny<CancellationToken>()), Times.Never);
    }

    [Fact(DisplayName = "When report details are required and the description is blank, the service rejects the report.")]
    public async Task ReportAsync_BlankDetails_Throws()
    {
        // Arrange
        _policy.Setup(p => p.GetSnapshotAsync(It.IsAny<CancellationToken>())).ReturnsAsync(Snapshot(true, true));
        var service = CreateService();

        // Act
        var act = () => service.ReportAsync(Guid.NewGuid(), Guid.NewGuid(), ReportReason.Spam, "   ", CancellationToken.None);

        // Assert
        var error = await Should.ThrowAsync<ArgumentException>(act);
        error.Message.ShouldBe("Report details are required.");
    }

    [Fact(DisplayName = "When reporting is enabled, the repository receives the report.")]
    public async Task ReportAsync_Enabled_CallsRepository()
    {
        // Arrange
        var commentId = Guid.NewGuid();
        var reporterId = Guid.NewGuid();
        _policy.Setup(p => p.GetSnapshotAsync(It.IsAny<CancellationToken>())).ReturnsAsync(Snapshot(true, false));
        _repository.Setup(r => r.ReportCommentAsync(commentId, reporterId, ReportReason.Spam, "spam links", It.IsAny<CancellationToken>())).ReturnsAsync(true);
        var service = CreateService();

        // Act
        var result = await service.ReportAsync(commentId, reporterId, ReportReason.Spam, "spam links", CancellationToken.None);

        // Assert
        result.Success.ShouldBeTrue();
    }

    [Fact(DisplayName = "When the caller cannot view the comment target, reporting returns not found.")]
    public async Task ReportAsync_InaccessibleTarget_ReturnsNotFound()
    {
        // Arrange
        _policy.Setup(p => p.GetSnapshotAsync(It.IsAny<CancellationToken>())).ReturnsAsync(Snapshot(true, false));
        _targetAccess.Setup(a => a.CanAccessCommentAsync(It.IsAny<Guid>(), It.IsAny<Guid?>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync(false);
        var service = CreateService();

        // Act
        var result = await service.ReportAsync(Guid.NewGuid(), Guid.NewGuid(), ReportReason.Spam, "spam", CancellationToken.None);

        // Assert
        result.NotFound.ShouldBeTrue();
        _repository.Verify(r => r.ReportCommentAsync(It.IsAny<Guid>(), It.IsAny<Guid>(), It.IsAny<ReportReason>(), It.IsAny<string>(), It.IsAny<CancellationToken>()), Times.Never);
    }

    private static SiteModelAdvancedPolicySnapshot Snapshot(bool reporting, bool requireDetails) =>
        new(false, false, reporting, requireDetails, false, false, false, false);
}