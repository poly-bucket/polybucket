using System.Threading;
using System.Threading.Tasks;
using Microsoft.AspNetCore.Mvc;
using Moq;
using PolyBucket.Api.Features.ModelModeration.GetApprovedModels.Domain;
using PolyBucket.Api.Features.ModelModeration.GetApprovedModels.Http;
using Shouldly;
using Xunit;

namespace PolyBucket.Api.Tests.Features.ModelModeration.GetApprovedModels.Http;

public class GetApprovedModelsControllerTests
{
    private readonly Mock<IGetApprovedModelsService> _service = new();

    [Fact(DisplayName = "Valid pagination returns the approved models.")]
    public async Task GetApprovedModels_Valid_ReturnsOk()
    {
        // Arrange
        var response = new ApprovedModelsResponse { Page = 1, PageSize = 20, TotalCount = 0 };
        _service.Setup(s => s.GetAsync(1, 20, It.IsAny<CancellationToken>())).ReturnsAsync(response);
        var controller = new GetApprovedModelsController(_service.Object);

        // Act
        var result = await controller.GetApprovedModels(1, 20, CancellationToken.None);

        // Assert
        result.Result.ShouldBeOfType<OkObjectResult>().Value.ShouldBe(response);
    }

    [Theory(DisplayName = "Invalid pagination parameters return BadRequest.")]
    [InlineData(0, 20)]
    [InlineData(1, 0)]
    [InlineData(1, 101)]
    public async Task GetApprovedModels_InvalidPaging_ReturnsBadRequest(int page, int pageSize)
    {
        // Arrange
        var controller = new GetApprovedModelsController(_service.Object);

        // Act
        var result = await controller.GetApprovedModels(page, pageSize, CancellationToken.None);

        // Assert
        result.Result.ShouldBeOfType<BadRequestObjectResult>();
        _service.Verify(s => s.GetAsync(It.IsAny<int>(), It.IsAny<int>(), It.IsAny<CancellationToken>()), Times.Never);
    }
}
