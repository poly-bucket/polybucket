using System;
using System.Threading;
using System.Threading.Tasks;
using Microsoft.AspNetCore.Mvc;
using Moq;
using PolyBucket.Api.Features.Reports.ResolveReport.Domain;
using PolyBucket.Api.Features.Reports.ResolveReport.Http;
using PolyBucket.Api.Tests.Testing;
using Shouldly;
using Xunit;

namespace PolyBucket.Api.Tests.Features.Reports.ResolveReport.Http;

public class ResolveReportControllerTests
{
    private readonly Mock<IResolveReportService> _service = new();
    private readonly Guid _moderatorId = Guid.NewGuid();

    [Fact(DisplayName = "When resolve succeeds, the controller returns Ok.")]
    public async Task ResolveReport_Valid_ReturnsOk()
    {
        // Arrange
        var reportId = Guid.NewGuid();
        _service
            .Setup(s => s.ResolveReportAsync(reportId, _moderatorId, "dismissed", It.IsAny<CancellationToken>()))
            .Returns(Task.CompletedTask);
        var controller = new ResolveReportController(_service.Object).WithUser(_moderatorId);

        // Act
        var result = await controller.ResolveReport(reportId, new ResolveReportRequest { Resolution = "dismissed" }, CancellationToken.None);

        // Assert
        result.ShouldBeOfType<OkResult>();
    }

    [Fact(DisplayName = "When the caller has no user id, ResolveReport throws.")]
    public async Task ResolveReport_NoUser_Throws()
    {
        // Arrange
        var controller = new ResolveReportController(_service.Object).WithUser(null);

        // Act
        var act = () => controller.ResolveReport(Guid.NewGuid(), new ResolveReportRequest { Resolution = "closed" }, CancellationToken.None);

        // Assert
        await Should.ThrowAsync<UnauthorizedAccessException>(act);
        _service.Verify(
            s => s.ResolveReportAsync(It.IsAny<Guid>(), It.IsAny<Guid>(), It.IsAny<string>(), It.IsAny<CancellationToken>()),
            Times.Never);
    }
}
