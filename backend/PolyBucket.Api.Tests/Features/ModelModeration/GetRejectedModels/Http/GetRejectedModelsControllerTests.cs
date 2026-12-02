using System.Threading;
using System.Threading.Tasks;
using Microsoft.AspNetCore.Mvc;
using Moq;
using PolyBucket.Api.Features.ModelModeration.GetRejectedModels.Domain;
using PolyBucket.Api.Features.ModelModeration.GetRejectedModels.Http;
using Shouldly;
using Xunit;

namespace PolyBucket.Api.Tests.Features.ModelModeration.GetRejectedModels.Http;

public class GetRejectedModelsControllerTests
{
    private readonly Mock<IGetRejectedModelsService> _service = new();

    [Fact(DisplayName = "Valid pagination returns the rejected models.")]
    public async Task GetRejectedModels_Valid_ReturnsOk()
    {
        // Arrange
        var response = new RejectedModelsResponse { Page = 1, PageSize = 20, TotalCount = 0 };
        _service.Setup(s => s.GetAsync(1, 20, It.IsAny<CancellationToken>())).ReturnsAsync(response);
        var controller = new GetRejectedModelsController(_service.Object);

        // Act
        var result = await controller.GetRejectedModels(1, 20, CancellationToken.None);

        // Assert
        result.Result.ShouldBeOfType<OkObjectResult>().Value.ShouldBe(response);
    }

    [Theory(DisplayName = "Invalid pagination parameters return BadRequest.")]
    [InlineData(0, 20)]
    [InlineData(1, 0)]
    [InlineData(1, 101)]
    public async Task GetRejectedModels_InvalidPaging_ReturnsBadRequest(int page, int pageSize)
    {
        // Arrange
        var controller = new GetRejectedModelsController(_service.Object);

        // Act
        var result = await controller.GetRejectedModels(page, pageSize, CancellationToken.None);

        // Assert
        result.Result.ShouldBeOfType<BadRequestObjectResult>();
        _service.Verify(s => s.GetAsync(It.IsAny<int>(), It.IsAny<int>(), It.IsAny<CancellationToken>()), Times.Never);
    }
}
