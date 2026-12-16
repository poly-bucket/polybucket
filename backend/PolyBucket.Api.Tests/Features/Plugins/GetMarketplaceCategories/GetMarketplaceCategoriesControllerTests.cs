using Microsoft.AspNetCore.Mvc;
using Moq;
using PolyBucket.Api.Features.Plugins.GetMarketplaceCategories.Domain;
using PolyBucket.Api.Features.Plugins.GetMarketplaceCategories.Http;
using PolyBucket.Api.Features.Plugins.Services;
using Shouldly;

namespace PolyBucket.Api.Tests.Features.Plugins.GetMarketplaceCategories;

public class GetMarketplaceCategoriesControllerTests
{
    [Fact(DisplayName = "When categories are listed, GetMarketplaceCategories returns Ok.")]
    public async Task GetMarketplaceCategories_ReturnsOk()
    {
        // Arrange
        var categories = new List<MarketplaceCategory> { new() { Id = "themes", Name = "Themes" } };
        var service = new Mock<IGetMarketplaceCategoriesService>();
        service.Setup(s => s.GetCategoriesAsync(It.IsAny<CancellationToken>())).ReturnsAsync(categories);
        var controller = new GetMarketplaceCategoriesController(service.Object);

        // Act
        var result = await controller.GetMarketplaceCategories(CancellationToken.None);

        // Assert
        result.Result.ShouldBeOfType<OkObjectResult>().Value.ShouldBe(categories);
    }
}
