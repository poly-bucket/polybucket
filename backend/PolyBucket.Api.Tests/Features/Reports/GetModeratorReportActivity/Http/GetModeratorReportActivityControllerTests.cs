using System.Threading;
using System.Threading.Tasks;
using Microsoft.AspNetCore.Mvc;
using Moq;
using PolyBucket.Api.Features.Reports.GetModeratorReportActivity.Domain;
using PolyBucket.Api.Features.Reports.GetModeratorReportActivity.Http;
using Shouldly;
using Xunit;

namespace PolyBucket.Api.Tests.Features.Reports.GetModeratorReportActivity.Http;

public class GetModeratorReportActivityControllerTests
{
    private readonly Mock<IGetModeratorReportActivityService> _service = new();

    [Fact(DisplayName = "When from date is after to date, moderator activity returns BadRequest.")]
    public async Task GetModeratorActivity_FromAfterTo_ReturnsBadRequest()
    {
        // Arrange
        var to = new DateTime(2024, 6, 1, 0, 0, 0, DateTimeKind.Utc);
        var from = to.AddDays(1);
        var controller = new GetModeratorReportActivityController(_service.Object);

        // Act
        var result = await controller.GetModeratorActivity(from, to, CancellationToken.None);

        // Assert
        result.ShouldBeOfType<BadRequestObjectResult>();
        _service.VerifyNoOtherCalls();
    }

    [Fact(DisplayName = "When the date bounds are equal, moderator activity calls the service.")]
    public async Task GetModeratorActivity_EqualBounds_ReturnsOk()
    {
        // Arrange
        var instant = new DateTime(2024, 6, 15, 12, 0, 0, DateTimeKind.Utc);
        var activity = new ModeratorReportActivityResponseDto();
        _service.Setup(s => s.GetModeratorActivityAsync(instant, instant, It.IsAny<CancellationToken>())).ReturnsAsync(activity);
        var controller = new GetModeratorReportActivityController(_service.Object);

        // Act
        var result = await controller.GetModeratorActivity(instant, instant, CancellationToken.None);

        // Assert
        result.ShouldBeOfType<OkObjectResult>().Value.ShouldBe(activity);
    }

    [Fact(DisplayName = "When only one date bound is set, moderator activity calls the service.")]
    public async Task GetModeratorActivity_SingleBound_ReturnsOk()
    {
        // Arrange
        var from = new DateTime(2024, 6, 1, 0, 0, 0, DateTimeKind.Utc);
        var activity = new ModeratorReportActivityResponseDto();
        _service.Setup(s => s.GetModeratorActivityAsync(from, null, It.IsAny<CancellationToken>())).ReturnsAsync(activity);
        var controller = new GetModeratorReportActivityController(_service.Object);

        // Act
        var result = await controller.GetModeratorActivity(from, null, CancellationToken.None);

        // Assert
        result.ShouldBeOfType<OkObjectResult>().Value.ShouldBe(activity);
    }

    [Fact(DisplayName = "When the date range is omitted, moderator activity returns the service payload.")]
    public async Task GetModeratorActivity_OpenRange_ReturnsOk()
    {
        // Arrange
        var activity = new ModeratorReportActivityResponseDto();
        _service.Setup(s => s.GetModeratorActivityAsync(null, null, It.IsAny<CancellationToken>())).ReturnsAsync(activity);
        var controller = new GetModeratorReportActivityController(_service.Object);

        // Act
        var result = await controller.GetModeratorActivity(cancellationToken: CancellationToken.None);

        // Assert
        result.ShouldBeOfType<OkObjectResult>().Value.ShouldBe(activity);
    }
}
