using System.Threading;
using System.Threading.Tasks;
using Microsoft.AspNetCore.Mvc;
using Moq;
using PolyBucket.Api.Features.Reports.GetReportTrends.Domain;
using PolyBucket.Api.Features.Reports.GetReportTrends.Http;
using Shouldly;
using Xunit;

namespace PolyBucket.Api.Tests.Features.Reports.GetReportTrends.Http;

public class GetReportTrendsControllerTests
{
    private readonly Mock<IGetReportTrendsService> _service = new();

    [Theory(DisplayName = "Days outside 1 to 365 return BadRequest.")]
    [InlineData(0)]
    [InlineData(366)]
    [InlineData(-1)]
    public async Task GetReportTrends_InvalidDays_ReturnsBadRequest(int days)
    {
        // Arrange
        var controller = new GetReportTrendsController(_service.Object);

        // Act
        var result = await controller.GetReportTrends("daily", days, CancellationToken.None);

        // Assert
        result.ShouldBeOfType<BadRequestObjectResult>();
        _service.VerifyNoOtherCalls();
    }

    [Theory(DisplayName = "Days 1 and 365 call the service.")]
    [InlineData(1)]
    [InlineData(365)]
    public async Task GetReportTrends_BoundaryDays_ReturnsOk(int days)
    {
        // Arrange
        var trends = new ReportTrendsResponseDto();
        _service.Setup(s => s.GetReportTrendsAsync("daily", days, It.IsAny<CancellationToken>())).ReturnsAsync(trends);
        var controller = new GetReportTrendsController(_service.Object);

        // Act
        var result = await controller.GetReportTrends("daily", days, CancellationToken.None);

        // Assert
        result.ShouldBeOfType<OkObjectResult>().Value.ShouldBe(trends);
    }

    [Theory(DisplayName = "A period other than daily, weekly, or monthly returns BadRequest.")]
    [InlineData("yearly")]
    [InlineData("")]
    public async Task GetReportTrends_InvalidPeriod_ReturnsBadRequest(string period)
    {
        // Arrange
        var controller = new GetReportTrendsController(_service.Object);

        // Act
        var result = await controller.GetReportTrends(period, 30, CancellationToken.None);

        // Assert
        result.ShouldBeOfType<BadRequestObjectResult>();
        _service.VerifyNoOtherCalls();
    }

    [Fact(DisplayName = "A mixed-case period calls the service with the original value.")]
    public async Task GetReportTrends_MixedCasePeriod_ReturnsOk()
    {
        // Arrange
        var trends = new ReportTrendsResponseDto();
        _service.Setup(s => s.GetReportTrendsAsync("Weekly", 30, It.IsAny<CancellationToken>())).ReturnsAsync(trends);
        var controller = new GetReportTrendsController(_service.Object);

        // Act
        var result = await controller.GetReportTrends("Weekly", 30, CancellationToken.None);

        // Assert
        result.ShouldBeOfType<OkObjectResult>().Value.ShouldBe(trends);
    }
}
