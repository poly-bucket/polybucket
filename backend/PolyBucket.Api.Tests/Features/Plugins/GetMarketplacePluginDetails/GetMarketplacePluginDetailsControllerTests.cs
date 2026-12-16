using Microsoft.AspNetCore.Mvc;
using Moq;
using PolyBucket.Api.Features.Plugins.GetMarketplacePluginDetails.Domain;
using PolyBucket.Api.Features.Plugins.GetMarketplacePluginDetails.Http;
using PolyBucket.Api.Features.Plugins.Services;
using Shouldly;

namespace PolyBucket.Api.Tests.Features.Plugins.GetMarketplacePluginDetails;

public class GetMarketplacePluginDetailsControllerTests
{
    [Fact(DisplayName = "When the listing is missing, GetMarketplacePlugin returns NotFound.")]
    public async Task GetMarketplacePlugin_Missing_ReturnsNotFound()
    {
        // Arrange
        var service = new Mock<IGetMarketplacePluginDetailsService>();
        service.Setup(s => s.GetPluginDetailsAsync("missing", It.IsAny<CancellationToken>())).ReturnsAsync((MarketplacePluginDetails?)null);
        var controller = new GetMarketplacePluginDetailsController(service.Object);

        // Act
        var result = await controller.GetMarketplacePlugin("missing", CancellationToken.None);

        // Assert
        result.Result.ShouldBeOfType<NotFoundObjectResult>();
    }

    [Fact(DisplayName = "When the listing exists, GetMarketplacePlugin returns Ok.")]
    public async Task GetMarketplacePlugin_Found_ReturnsOk()
    {
        // Arrange
        var listing = new MarketplacePluginDetails { Id = "sample", Name = "Sample" };
        var service = new Mock<IGetMarketplacePluginDetailsService>();
        service.Setup(s => s.GetPluginDetailsAsync("sample", It.IsAny<CancellationToken>())).ReturnsAsync(listing);
        var controller = new GetMarketplacePluginDetailsController(service.Object);

        // Act
        var result = await controller.GetMarketplacePlugin("sample", CancellationToken.None);

        // Assert
        result.Result.ShouldBeOfType<OkObjectResult>().Value.ShouldBe(listing);
    }
}
