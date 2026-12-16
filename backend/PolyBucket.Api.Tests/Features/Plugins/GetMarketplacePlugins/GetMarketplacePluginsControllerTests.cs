using Microsoft.AspNetCore.Mvc;
using Moq;
using PolyBucket.Api.Features.Plugins.GetMarketplacePlugins.Domain;
using PolyBucket.Api.Features.Plugins.GetMarketplacePlugins.Http;
using PolyBucket.Api.Features.Plugins.Services;
using Shouldly;

namespace PolyBucket.Api.Tests.Features.Plugins.GetMarketplacePlugins;

public class GetMarketplacePluginsControllerTests
{
    [Fact(DisplayName = "When the catalog is returned, GetMarketplacePlugins returns Ok.")]
    public async Task GetMarketplacePlugins_ReturnsOk()
    {
        // Arrange
        var expected = new MarketplacePluginsResponse { Page = 1, PageSize = 20 };
        var service = new Mock<IGetMarketplacePluginsService>();
        service.Setup(s => s.GetPluginsAsync(1, 20, "themes", "dark", "frontend", It.IsAny<CancellationToken>())).ReturnsAsync(expected);
        var controller = new GetMarketplacePluginsController(service.Object);

        // Act
        var result = await controller.GetMarketplacePlugins(1, 20, "themes", "dark", "frontend", CancellationToken.None);

        // Assert
        result.Result.ShouldBeOfType<OkObjectResult>().Value.ShouldBe(expected);
    }
}
