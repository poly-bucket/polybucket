using System;
using System.Threading;
using System.Threading.Tasks;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;
using Moq;
using PolyBucket.Api.Features.Comments.ReportComment.Domain;
using PolyBucket.Api.Features.Comments.ReportComment.Http;
using PolyBucket.Database.Entities.Reports;
using Shouldly;
using Xunit;

namespace PolyBucket.Api.Tests.Features.Comments.ReportComment;

public class ReportCommentControllerTests
{
    private readonly Mock<IReportCommentService> _service = new();
    private readonly Guid _userId = Guid.NewGuid();

    [Fact(DisplayName = "When a report is submitted, the controller returns Ok.")]
    public async Task ReportComment_Success_ReturnsOk()
    {
        // Arrange
        _service.Setup(s => s.ReportAsync(It.IsAny<Guid>(), _userId, ReportReason.Spam, "spam", It.IsAny<CancellationToken>()))
            .ReturnsAsync(new ReportCommentResult(true, false));
        var controller = new ReportCommentController(_service.Object).WithUser(_userId);

        // Act
        var result = await controller.ReportComment(
            Guid.NewGuid(),
            new ReportCommentRequest { Reason = ReportReason.Spam, Description = "spam" },
            CancellationToken.None);

        // Assert
        result.ShouldBeOfType<OkObjectResult>();
    }

    [Fact(DisplayName = "When the report is not stored, the controller returns BadRequest.")]
    public async Task ReportComment_NotStored_ReturnsBadRequest()
    {
        // Arrange
        _service.Setup(s => s.ReportAsync(It.IsAny<Guid>(), _userId, ReportReason.Spam, "spam", It.IsAny<CancellationToken>()))
            .ReturnsAsync(new ReportCommentResult(false, false));
        var controller = new ReportCommentController(_service.Object).WithUser(_userId);

        // Act
        var result = await controller.ReportComment(
            Guid.NewGuid(),
            new ReportCommentRequest { Reason = ReportReason.Spam, Description = "spam" },
            CancellationToken.None);

        // Assert
        result.ShouldBeOfType<BadRequestObjectResult>();
    }

    [Fact(DisplayName = "When reporting is disabled, the controller returns Forbidden.")]
    public async Task ReportComment_Disabled_ReturnsForbidden()
    {
        // Arrange
        _service.Setup(s => s.ReportAsync(It.IsAny<Guid>(), _userId, ReportReason.Spam, "spam", It.IsAny<CancellationToken>()))
            .ThrowsAsync(new UnauthorizedAccessException("Reporting is disabled on this site."));
        var controller = new ReportCommentController(_service.Object).WithUser(_userId);

        // Act
        var result = await controller.ReportComment(
            Guid.NewGuid(),
            new ReportCommentRequest { Reason = ReportReason.Spam, Description = "spam" },
            CancellationToken.None);

        // Assert
        result.ShouldBeOfType<ObjectResult>().StatusCode.ShouldBe(StatusCodes.Status403Forbidden);
    }

    [Fact(DisplayName = "When the description is rejected, the controller returns BadRequest.")]
    public async Task ReportComment_InvalidDescription_ReturnsBadRequest()
    {
        // Arrange
        _service.Setup(s => s.ReportAsync(It.IsAny<Guid>(), _userId, ReportReason.Spam, "spam", It.IsAny<CancellationToken>()))
            .ThrowsAsync(new ArgumentException("Report details are required."));
        var controller = new ReportCommentController(_service.Object).WithUser(_userId);

        // Act
        var result = await controller.ReportComment(
            Guid.NewGuid(),
            new ReportCommentRequest { Reason = ReportReason.Spam, Description = "spam" },
            CancellationToken.None);

        // Assert
        result.ShouldBeOfType<BadRequestObjectResult>();
    }

    [Fact(DisplayName = "When the caller has no user id claim, the controller returns Unauthorized.")]
    public async Task ReportComment_NoUser_ReturnsUnauthorized()
    {
        // Arrange
        var controller = new ReportCommentController(_service.Object).WithUser(null);

        // Act
        var result = await controller.ReportComment(
            Guid.NewGuid(),
            new ReportCommentRequest { Reason = ReportReason.Spam, Description = "spam" },
            CancellationToken.None);

        // Assert
        result.ShouldBeOfType<UnauthorizedResult>();
        _service.Verify(s => s.ReportAsync(It.IsAny<Guid>(), It.IsAny<Guid>(), It.IsAny<ReportReason>(), It.IsAny<string>(), It.IsAny<CancellationToken>()), Times.Never);
    }

    [Fact(DisplayName = "When the comment target is inaccessible, the controller returns NotFound.")]
    public async Task ReportComment_InaccessibleTarget_ReturnsNotFound()
    {
        // Arrange
        _service.Setup(s => s.ReportAsync(It.IsAny<Guid>(), _userId, ReportReason.Spam, "spam", It.IsAny<CancellationToken>()))
            .ReturnsAsync(new ReportCommentResult(false, true));
        var controller = new ReportCommentController(_service.Object).WithUser(_userId);

        // Act
        var result = await controller.ReportComment(
            Guid.NewGuid(),
            new ReportCommentRequest { Reason = ReportReason.Spam, Description = "spam" },
            CancellationToken.None);

        // Assert
        result.ShouldBeOfType<NotFoundResult>();
    }
}