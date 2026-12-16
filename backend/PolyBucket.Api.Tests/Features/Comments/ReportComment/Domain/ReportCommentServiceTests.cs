using System.Threading;
using System.Threading.Tasks;
using Moq;
using PolyBucket.Api.Features.Comments.ReportComment.Domain;
using PolyBucket.Api.Features.Comments.ReportComment.Repository;
using PolyBucket.Api.Features.SystemSettings.Services;
using Shouldly;
using Xunit;

namespace PolyBucket.Api.Tests.Features.Comments.ReportComment.Domain;

public class ReportCommentServiceTests
{
    private readonly Mock<IReportCommentRepository> _repository = new();
    private readonly Mock<ISiteModelAdvancedPolicy> _policy = new();

    [Fact(DisplayName = "When reporting is disabled, the service refuses the report.")]
    public async Task ReportAsync_Disabled_Throws()
    {
        // Arrange
        _policy.Setup(p => p.GetSnapshotAsync(It.IsAny<CancellationToken>())).ReturnsAsync(Snapshot(false, true));
        var service = new ReportCommentService(_repository.Object, _policy.Object);

        // Act
        var act = () => service.ReportAsync(Guid.NewGuid(), Guid.NewGuid(), "spam", CancellationToken.None);

        // Assert
        var error = await Should.ThrowAsync<UnauthorizedAccessException>(act);
        error.Message.ShouldBe("Reporting is disabled on this site.");
        _repository.Verify(r => r.ReportCommentAsync(It.IsAny<Guid>(), It.IsAny<Guid>(), It.IsAny<string>(), It.IsAny<CancellationToken>()), Times.Never);
    }

    [Fact(DisplayName = "When report details are required and the reason is blank, the service rejects the report.")]
    public async Task ReportAsync_BlankDetails_Throws()
    {
        // Arrange
        _policy.Setup(p => p.GetSnapshotAsync(It.IsAny<CancellationToken>())).ReturnsAsync(Snapshot(true, true));
        var service = new ReportCommentService(_repository.Object, _policy.Object);

        // Act
        var act = () => service.ReportAsync(Guid.NewGuid(), Guid.NewGuid(), "   ", CancellationToken.None);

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
        _repository.Setup(r => r.ReportCommentAsync(commentId, reporterId, "spam", It.IsAny<CancellationToken>())).ReturnsAsync(true);
        var service = new ReportCommentService(_repository.Object, _policy.Object);

        // Act
        var reported = await service.ReportAsync(commentId, reporterId, "spam", CancellationToken.None);

        // Assert
        reported.ShouldBeTrue();
    }

    private static SiteModelAdvancedPolicySnapshot Snapshot(bool reporting, bool requireDetails) =>
        new(false, false, reporting, requireDetails, false, false, false, false);
}
