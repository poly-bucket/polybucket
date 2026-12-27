using System.Threading;
using System.Threading.Tasks;
using Moq;
using PolyBucket.Api.Features.Reports.SubmitReport.Domain;
using PolyBucket.Api.Features.Reports.SubmitReport.Repository;
using PolyBucket.Api.Features.SystemSettings.Services;
using Shouldly;
using Xunit;

namespace PolyBucket.Api.Tests.Features.Reports.SubmitReport.Domain;

public class SubmitReportServiceTests
{
    private readonly Mock<ISubmitReportRepository> _repository = new();
    private readonly Mock<ISiteModelAdvancedPolicy> _policy = new();

    [Fact(DisplayName = "When reporting is disabled, the service refuses the report.")]
    public async Task SubmitReportAsync_Disabled_Throws()
    {
        // Arrange
        _policy.Setup(p => p.GetSnapshotAsync(It.IsAny<CancellationToken>())).ReturnsAsync(Snapshot(false, true));
        var service = new SubmitReportService(_repository.Object, _policy.Object);

        // Act
        var act = () => service.SubmitReportAsync(ReportType.Model, Guid.NewGuid(), Guid.NewGuid(), ReportReason.Spam, "spam", CancellationToken.None);

        // Assert
        var error = await Should.ThrowAsync<UnauthorizedAccessException>(act);
        error.Message.ShouldBe("Reporting is disabled on this site.");
        _repository.Verify(r => r.CreateAsync(It.IsAny<Report>(), It.IsAny<CancellationToken>()), Times.Never);
    }

    [Fact(DisplayName = "When report details are required and the description is blank, the service rejects the report.")]
    public async Task SubmitReportAsync_BlankDetails_Throws()
    {
        // Arrange
        _policy.Setup(p => p.GetSnapshotAsync(It.IsAny<CancellationToken>())).ReturnsAsync(Snapshot(true, true));
        var service = new SubmitReportService(_repository.Object, _policy.Object);

        // Act
        var act = () => service.SubmitReportAsync(ReportType.Model, Guid.NewGuid(), Guid.NewGuid(), ReportReason.Spam, "   ", CancellationToken.None);

        // Assert
        var error = await Should.ThrowAsync<ArgumentException>(act);
        error.Message.ShouldBe("Report details are required.");
        _repository.Verify(r => r.CreateAsync(It.IsAny<Report>(), It.IsAny<CancellationToken>()), Times.Never);
    }

    [Fact(DisplayName = "When details are not required, a blank description is stored.")]
    public async Task SubmitReportAsync_BlankDetailsAllowed_CreatesReport()
    {
        // Arrange
        var reporterId = Guid.NewGuid();
        _policy.Setup(p => p.GetSnapshotAsync(It.IsAny<CancellationToken>())).ReturnsAsync(Snapshot(true, false));
        _repository.Setup(r => r.CreateAsync(It.IsAny<Report>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync((Report report, CancellationToken _) => report);
        var service = new SubmitReportService(_repository.Object, _policy.Object);

        // Act
        var created = await service.SubmitReportAsync(ReportType.Comment, Guid.NewGuid(), reporterId, ReportReason.Other, "", CancellationToken.None);

        // Assert
        created.Description.ShouldBe("");
        created.ReporterId.ShouldBe(reporterId);
        created.IsResolved.ShouldBeFalse();
        _repository.Verify(r => r.CreateAsync(It.Is<Report>(report => report.Description == ""), It.IsAny<CancellationToken>()), Times.Once);
    }

    [Fact(DisplayName = "When reporting is enabled, the stored report is unresolved and owned by the caller.")]
    public async Task SubmitReportAsync_Enabled_CreatesUnresolvedReport()
    {
        // Arrange
        var targetId = Guid.NewGuid();
        var reporterId = Guid.NewGuid();
        _policy.Setup(p => p.GetSnapshotAsync(It.IsAny<CancellationToken>())).ReturnsAsync(Snapshot(true, true));
        _repository.Setup(r => r.CreateAsync(It.IsAny<Report>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync((Report report, CancellationToken _) => report);
        var service = new SubmitReportService(_repository.Object, _policy.Object);

        // Act
        var created = await service.SubmitReportAsync(ReportType.Model, targetId, reporterId, ReportReason.Spam, "spam links", CancellationToken.None);

        // Assert
        created.Type.ShouldBe(ReportType.Model);
        created.TargetId.ShouldBe(targetId);
        created.ReporterId.ShouldBe(reporterId);
        created.Reason.ShouldBe(ReportReason.Spam);
        created.Description.ShouldBe("spam links");
        created.IsResolved.ShouldBeFalse();
        created.Resolution.ShouldBe(string.Empty);
        _repository.Verify(r => r.CreateAsync(created, It.IsAny<CancellationToken>()), Times.Once);
    }

    [Fact(DisplayName = "When the caller reports their own content, the service rejects the report.")]
    public async Task SubmitReportAsync_SelfReport_ThrowsArgumentException()
    {
        // Arrange
        var targetId = Guid.NewGuid();
        var reporterId = Guid.NewGuid();
        _policy.Setup(p => p.GetSnapshotAsync(It.IsAny<CancellationToken>())).ReturnsAsync(Snapshot(true, true));
        _repository.Setup(r => r.GetTargetOwnerIdAsync(ReportType.Model, targetId, It.IsAny<CancellationToken>())).ReturnsAsync(reporterId);
        var service = new SubmitReportService(_repository.Object, _policy.Object);

        // Act
        var act = () => service.SubmitReportAsync(ReportType.Model, targetId, reporterId, ReportReason.Spam, "self report", CancellationToken.None);

        // Assert
        var error = await Should.ThrowAsync<ArgumentException>(act);
        error.Message.ShouldBe("You cannot report your own content.");
        _repository.Verify(r => r.CreateAsync(It.IsAny<Report>(), It.IsAny<CancellationToken>()), Times.Never);
    }

    [Fact(DisplayName = "When the caller already has an unresolved report for the same target, the service throws InvalidOperationException.")]
    public async Task SubmitReportAsync_DuplicateUnresolved_ThrowsInvalidOperationException()
    {
        // Arrange
        var targetId = Guid.NewGuid();
        var reporterId = Guid.NewGuid();
        _policy.Setup(p => p.GetSnapshotAsync(It.IsAny<CancellationToken>())).ReturnsAsync(Snapshot(true, true));
        _repository.Setup(r => r.GetTargetOwnerIdAsync(ReportType.Model, targetId, It.IsAny<CancellationToken>())).ReturnsAsync(Guid.NewGuid());
        _repository.Setup(r => r.HasUnresolvedReportAsync(reporterId, ReportType.Model, targetId, It.IsAny<CancellationToken>())).ReturnsAsync(true);
        var service = new SubmitReportService(_repository.Object, _policy.Object);

        // Act
        var act = () => service.SubmitReportAsync(ReportType.Model, targetId, reporterId, ReportReason.Spam, "duplicate", CancellationToken.None);

        // Assert
        var error = await Should.ThrowAsync<InvalidOperationException>(act);
        error.Message.ShouldBe("You have already submitted an open report for this item.");
        _repository.Verify(r => r.CreateAsync(It.IsAny<Report>(), It.IsAny<CancellationToken>()), Times.Never);
    }

    private static SiteModelAdvancedPolicySnapshot Snapshot(bool reporting, bool requireDetails) =>
        new(false, false, reporting, requireDetails, false, false, false, false);
}
