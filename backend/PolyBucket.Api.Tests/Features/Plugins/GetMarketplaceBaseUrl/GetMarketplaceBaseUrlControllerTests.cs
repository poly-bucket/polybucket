using Microsoft.AspNetCore.Mvc;
using Moq;
using PolyBucket.Api.Features.Plugins.GetMarketplaceBaseUrl.Domain;
using PolyBucket.Api.Features.Plugins.GetMarketplaceBaseUrl.Http;
using Shouldly;

namespace PolyBucket.Api.Tests.Features.Plugins.GetMarketplaceBaseUrl;

public class GetMarketplaceBaseUrlControllerTests
{
    [Fact(DisplayName = "When the base URL is stored, GetMarketplaceBaseUrl returns Ok.")]
    public async Task GetMarketplaceBaseUrl_ReturnsOk()
    {
        // Arrange
        var service = new Mock<IGetMarketplaceBaseUrlService>();
        service.Setup(s => s.GetBaseUrlAsync(It.IsAny<CancellationToken>())).ReturnsAsync("https://market.example.com");
        var controller = new GetMarketplaceBaseUrlController(service.Object);

        // Act
        var result = await controller.GetMarketplaceBaseUrl(CancellationToken.None);

        // Assert
        var ok = result.Result.ShouldBeOfType<OkObjectResult>();
        ok.Value.ShouldBeOfType<MarketplaceBaseUrlResponse>().BaseUrl.ShouldBe("https://market.example.com");
    }
}
