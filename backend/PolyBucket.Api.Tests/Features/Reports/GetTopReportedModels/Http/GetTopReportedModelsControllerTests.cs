using System.Threading;
using System.Threading.Tasks;
using Microsoft.AspNetCore.Mvc;
using Moq;
using PolyBucket.Api.Features.Reports.GetTopReportedModels.Domain;
using PolyBucket.Api.Features.Reports.GetTopReportedModels.Http;
using Shouldly;
using Xunit;

namespace PolyBucket.Api.Tests.Features.Reports.GetTopReportedModels.Http;

public class GetTopReportedModelsControllerTests
{
    private readonly Mock<IGetTopReportedModelsService> _service = new();

    [Theory(DisplayName = "A limit outside 1 to 100 returns BadRequest.")]
    [InlineData(0)]
    [InlineData(101)]
    [InlineData(-1)]
    public async Task GetTopReportedModels_InvalidLimit_ReturnsBadRequest(int limit)
    {
        // Arrange
        var controller = new GetTopReportedModelsController(_service.Object);

        // Act
        var result = await controller.GetTopReportedModels(limit, CancellationToken.None);

        // Assert
        result.ShouldBeOfType<BadRequestObjectResult>();
        _service.VerifyNoOtherCalls();
    }

    [Theory(DisplayName = "Limits 1 and 100 return Ok.")]
    [InlineData(1)]
    [InlineData(100)]
    public async Task GetTopReportedModels_BoundaryLimit_ReturnsOk(int limit)
    {
        // Arrange
        var payload = new TopReportedModelsResponseDto();
        _service.Setup(s => s.GetTopReportedModelsAsync(limit, It.IsAny<CancellationToken>())).ReturnsAsync(payload);
        var controller = new GetTopReportedModelsController(_service.Object);

        // Act
        var result = await controller.GetTopReportedModels(limit, CancellationToken.None);

        // Assert
        result.ShouldBeOfType<OkObjectResult>().Value.ShouldBe(payload);
    }
}
