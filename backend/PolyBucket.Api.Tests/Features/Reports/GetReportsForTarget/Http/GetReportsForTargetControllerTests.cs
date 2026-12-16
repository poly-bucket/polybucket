using System;
using System.Collections.Generic;
using System.Threading;
using System.Threading.Tasks;
using Microsoft.AspNetCore.Mvc;
using Moq;
using PolyBucket.Api.Features.Reports.Domain;
using PolyBucket.Api.Features.Reports.GetReportsForTarget.Domain;
using PolyBucket.Api.Features.Reports.GetReportsForTarget.Http;
using Shouldly;
using Xunit;

namespace PolyBucket.Api.Tests.Features.Reports.GetReportsForTarget.Http;

public class GetReportsForTargetControllerTests
{
    [Fact(DisplayName = "Get reports for target returns Ok with matching reports.")]
    public async Task GetReportsForTarget_ReturnsOk()
    {
        // Arrange
        var targetId = Guid.NewGuid();
        var reports = new List<Report>();
        var service = new Mock<IGetReportsForTargetService>();
        service.Setup(s => s.GetReportsForTargetAsync(ReportType.Model, targetId, It.IsAny<CancellationToken>())).ReturnsAsync(reports);
        var controller = new GetReportsForTargetController(service.Object);

        // Act
        var result = await controller.GetReportsForTarget(targetId, ReportType.Model, CancellationToken.None);

        // Assert
        result.ShouldBeOfType<OkObjectResult>().Value.ShouldBe(reports);
    }

    [Fact(DisplayName = "When the target has no reports, the controller returns Ok with an empty list.")]
    public async Task GetReportsForTarget_Empty_ReturnsOk()
    {
        // Arrange
        var targetId = Guid.NewGuid();
        var reports = new List<Report>();
        var service = new Mock<IGetReportsForTargetService>();
        service.Setup(s => s.GetReportsForTargetAsync(ReportType.Comment, targetId, It.IsAny<CancellationToken>())).ReturnsAsync(reports);
        var controller = new GetReportsForTargetController(service.Object);

        // Act
        var result = await controller.GetReportsForTarget(targetId, ReportType.Comment, CancellationToken.None);

        // Assert
        var body = result.ShouldBeOfType<OkObjectResult>().Value.ShouldBeAssignableTo<IEnumerable<Report>>();
        body.ShouldBeEmpty();
    }
}
