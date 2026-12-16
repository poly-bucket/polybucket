using System.Threading;
using System.Threading.Tasks;
using Moq;
using PolyBucket.Api.Features.Reports.ResolveReport.Domain;
using PolyBucket.Api.Features.Reports.ResolveReport.Repository;
using Shouldly;
using Xunit;

namespace PolyBucket.Api.Tests.Features.Reports.ResolveReport.Domain;

public class ResolveReportServiceTests
{
    private readonly Mock<IResolveReportRepository> _repository = new();

    [Fact(DisplayName = "When the report is missing, resolve does not update a row.")]
    public async Task ResolveReportAsync_Missing_DoesNotUpdate()
    {
        // Arrange
        var reportId = Guid.NewGuid();
        _repository.Setup(r => r.GetByIdAsync(reportId, It.IsAny<CancellationToken>())).ReturnsAsync((Report?)null);
        var service = new ResolveReportService(_repository.Object);

        // Act
        await service.ResolveReportAsync(reportId, Guid.NewGuid(), "closed", CancellationToken.None);

        // Assert
        _repository.Verify(r => r.UpdateAsync(It.IsAny<Report>(), It.IsAny<CancellationToken>()), Times.Never);
    }

    [Fact(DisplayName = "When the report exists, resolve stores the moderator and the resolution.")]
    public async Task ResolveReportAsync_Found_UpdatesReport()
    {
        // Arrange
        var reportId = Guid.NewGuid();
        var resolverId = Guid.NewGuid();
        var report = new Report
        {
            Id = reportId,
            Type = ReportType.Model,
            TargetId = Guid.NewGuid(),
            ReporterId = Guid.NewGuid(),
            Reason = ReportReason.Spam,
            Description = "spam",
            Resolution = string.Empty
        };
        _repository.Setup(r => r.GetByIdAsync(reportId, It.IsAny<CancellationToken>())).ReturnsAsync(report);
        _repository.Setup(r => r.UpdateAsync(report, It.IsAny<CancellationToken>())).Returns(Task.CompletedTask);
        var service = new ResolveReportService(_repository.Object);
        var before = DateTime.UtcNow;

        // Act
        await service.ResolveReportAsync(reportId, resolverId, "removed", CancellationToken.None);

        // Assert
        report.IsResolved.ShouldBeTrue();
        report.Resolution.ShouldBe("removed");
        report.ResolvedById.ShouldBe(resolverId);
        report.ResolvedAt.ShouldNotBeNull();
        report.ResolvedAt.Value.ShouldBeGreaterThanOrEqualTo(before);
        _repository.Verify(r => r.UpdateAsync(report, It.IsAny<CancellationToken>()), Times.Once);
    }
}
