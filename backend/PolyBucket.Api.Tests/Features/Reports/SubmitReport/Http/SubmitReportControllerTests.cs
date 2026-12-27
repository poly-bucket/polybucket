using System;
using System.Reflection;
using System.Threading;
using System.Threading.Tasks;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.RateLimiting;
using Moq;
using PolyBucket.Api.Extensions;
using PolyBucket.Api.Features.Reports.Domain;
using PolyBucket.Api.Features.Reports.SubmitReport.Domain;
using PolyBucket.Api.Features.Reports.SubmitReport.Http;
using PolyBucket.Api.Tests.Testing;
using Shouldly;
using Xunit;

namespace PolyBucket.Api.Tests.Features.Reports.SubmitReport.Http;

public class SubmitReportControllerTests
{
    private readonly Mock<ISubmitReportService> _service = new();
    private readonly Guid _userId = Guid.NewGuid();

    [Fact(DisplayName = "When submit succeeds, the controller returns Ok with the created report.")]
    public async Task SubmitReport_Valid_ReturnsOk()
    {
        // Arrange
        var request = new SubmitReportRequest
        {
            Type = ReportType.Model,
            TargetId = Guid.NewGuid(),
            Reason = ReportReason.Spam,
            Description = "Looks like spam content"
        };
        var report = new Report
        {
            Type = request.Type,
            TargetId = request.TargetId,
            ReporterId = _userId,
            Reason = request.Reason,
            Description = request.Description,
            Resolution = string.Empty
        };
        _service
            .Setup(s => s.SubmitReportAsync(request.Type, request.TargetId, _userId, request.Reason, request.Description, It.IsAny<CancellationToken>()))
            .ReturnsAsync(report);
        var controller = new SubmitReportController(_service.Object).WithUser(_userId);

        // Act
        var result = await controller.SubmitReport(request, CancellationToken.None);

        // Assert
        result.ShouldBeOfType<OkObjectResult>().Value.ShouldBe(report);
    }

    [Fact(DisplayName = "When the caller has no user id, SubmitReport returns Forbidden.")]
    public async Task SubmitReport_NoUser_ReturnsForbidden()
    {
        // Arrange
        var controller = new SubmitReportController(_service.Object).WithUser(null);

        // Act
        var result = await controller.SubmitReport(Request(), CancellationToken.None);

        // Assert
        result.ShouldBeOfType<ObjectResult>().StatusCode.ShouldBe(StatusCodes.Status403Forbidden);
        _service.VerifyNoOtherCalls();
    }

    [Fact(DisplayName = "When reporting is disabled, SubmitReport returns Forbidden.")]
    public async Task SubmitReport_ReportingDisabled_ReturnsForbidden()
    {
        // Arrange
        _service
            .Setup(s => s.SubmitReportAsync(It.IsAny<ReportType>(), It.IsAny<Guid>(), _userId, It.IsAny<ReportReason>(), It.IsAny<string>(), It.IsAny<CancellationToken>()))
            .ThrowsAsync(new UnauthorizedAccessException("Reporting is disabled on this site."));
        var controller = new SubmitReportController(_service.Object).WithUser(_userId);

        // Act
        var result = await controller.SubmitReport(Request(), CancellationToken.None);

        // Assert
        result.ShouldBeOfType<ObjectResult>().StatusCode.ShouldBe(StatusCodes.Status403Forbidden);
    }

    [Fact(DisplayName = "When report details are rejected, SubmitReport returns BadRequest.")]
    public async Task SubmitReport_InvalidDetails_ReturnsBadRequest()
    {
        // Arrange
        _service
            .Setup(s => s.SubmitReportAsync(It.IsAny<ReportType>(), It.IsAny<Guid>(), _userId, It.IsAny<ReportReason>(), It.IsAny<string>(), It.IsAny<CancellationToken>()))
            .ThrowsAsync(new ArgumentException("Report details are required."));
        var controller = new SubmitReportController(_service.Object).WithUser(_userId);

        // Act
        var result = await controller.SubmitReport(Request(), CancellationToken.None);

        // Assert
        result.ShouldBeOfType<BadRequestObjectResult>().Value.ShouldBe("Report details are required.");
    }

    [Fact(DisplayName = "When a duplicate open report is rejected, SubmitReport returns Conflict.")]
    public async Task SubmitReport_DuplicateOpenReport_ReturnsConflict()
    {
        // Arrange
        _service
            .Setup(s => s.SubmitReportAsync(It.IsAny<ReportType>(), It.IsAny<Guid>(), _userId, It.IsAny<ReportReason>(), It.IsAny<string>(), It.IsAny<CancellationToken>()))
            .ThrowsAsync(new InvalidOperationException("You have already submitted an open report for this item."));
        var controller = new SubmitReportController(_service.Object).WithUser(_userId);

        // Act
        var result = await controller.SubmitReport(Request(), CancellationToken.None);

        // Assert
        result.ShouldBeOfType<ConflictObjectResult>().Value.ShouldBe("You have already submitted an open report for this item.");
    }

    [Fact(DisplayName = "SubmitReport uses the report-submission rate limiting policy.")]
    public void SubmitReport_ShouldHaveReportSubmissionRateLimiting()
    {
        // Arrange
        var method = typeof(SubmitReportController).GetMethod(nameof(SubmitReportController.SubmitReport));

        // Act
        var attribute = method!.GetCustomAttribute<EnableRateLimitingAttribute>();

        // Assert
        attribute.ShouldNotBeNull();
        attribute!.PolicyName.ShouldBe(RequestSecurityServiceCollectionExtensions.ReportSubmissionPolicy);
    }

    private static SubmitReportRequest Request() => new()
    {
        Type = ReportType.Model,
        TargetId = Guid.NewGuid(),
        Reason = ReportReason.Spam,
        Description = "Looks like spam content"
    };
}
