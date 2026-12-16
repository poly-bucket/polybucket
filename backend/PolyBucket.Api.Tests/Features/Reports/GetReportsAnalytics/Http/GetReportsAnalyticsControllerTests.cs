using System.Threading;
using System.Threading.Tasks;
using Microsoft.AspNetCore.Mvc;
using Moq;
using PolyBucket.Api.Features.Reports.GetReportsAnalytics.Domain;
using PolyBucket.Api.Features.Reports.GetReportsAnalytics.Http;
using Shouldly;
using Xunit;

namespace PolyBucket.Api.Tests.Features.Reports.GetReportsAnalytics.Http;

public class GetReportsAnalyticsControllerTests
{
    private readonly Mock<IGetReportsAnalyticsService> _service = new();

    [Fact(DisplayName = "When from date is after to date, analytics returns BadRequest.")]
    public async Task GetReportsAnalytics_FromAfterTo_ReturnsBadRequest()
    {
        // Arrange
        var to = new DateTime(2024, 6, 1, 0, 0, 0, DateTimeKind.Utc);
        var from = to.AddDays(1);
        var controller = new GetReportsAnalyticsController(_service.Object);

        // Act
        var result = await controller.GetReportsAnalytics(from, to, CancellationToken.None);

        // Assert
        result.ShouldBeOfType<BadRequestObjectResult>();
        _service.VerifyNoOtherCalls();
    }

    [Fact(DisplayName = "When the date bounds are equal, analytics calls the service.")]
    public async Task GetReportsAnalytics_EqualBounds_ReturnsOk()
    {
        // Arrange
        var instant = new DateTime(2024, 6, 15, 12, 0, 0, DateTimeKind.Utc);
        var analytics = new ReportsAnalyticsResponseDto();
        _service.Setup(s => s.GetReportsAnalyticsAsync(instant, instant, It.IsAny<CancellationToken>())).ReturnsAsync(analytics);
        var controller = new GetReportsAnalyticsController(_service.Object);

        // Act
        var result = await controller.GetReportsAnalytics(instant, instant, CancellationToken.None);

        // Assert
        result.ShouldBeOfType<OkObjectResult>().Value.ShouldBe(analytics);
    }

    [Fact(DisplayName = "When only one date bound is set, analytics calls the service.")]
    public async Task GetReportsAnalytics_SingleBound_ReturnsOk()
    {
        // Arrange
        var from = new DateTime(2024, 6, 1, 0, 0, 0, DateTimeKind.Utc);
        var analytics = new ReportsAnalyticsResponseDto();
        _service.Setup(s => s.GetReportsAnalyticsAsync(from, null, It.IsAny<CancellationToken>())).ReturnsAsync(analytics);
        var controller = new GetReportsAnalyticsController(_service.Object);

        // Act
        var result = await controller.GetReportsAnalytics(from, null, CancellationToken.None);

        // Assert
        result.ShouldBeOfType<OkObjectResult>().Value.ShouldBe(analytics);
    }

    [Fact(DisplayName = "When the date range is omitted, analytics returns Ok.")]
    public async Task GetReportsAnalytics_OpenRange_ReturnsOk()
    {
        // Arrange
        var analytics = new ReportsAnalyticsResponseDto();
        _service.Setup(s => s.GetReportsAnalyticsAsync(null, null, It.IsAny<CancellationToken>())).ReturnsAsync(analytics);
        var controller = new GetReportsAnalyticsController(_service.Object);

        // Act
        var result = await controller.GetReportsAnalytics(cancellationToken: CancellationToken.None);

        // Assert
        result.ShouldBeOfType<OkObjectResult>().Value.ShouldBe(analytics);
    }
}
