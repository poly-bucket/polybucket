using Microsoft.AspNetCore.Mvc;
using Moq;
using PolyBucket.Api.Features.Plugins.GetMarketplaceBaseUrl.Http;
using PolyBucket.Api.Features.Plugins.UpdateMarketplaceBaseUrl.Domain;
using PolyBucket.Api.Features.Plugins.UpdateMarketplaceBaseUrl.Http;
using Shouldly;

namespace PolyBucket.Api.Tests.Features.Plugins.UpdateMarketplaceBaseUrl;

public class UpdateMarketplaceBaseUrlControllerTests
{
    [Fact(DisplayName = "When the base URL is invalid, UpdateMarketplaceBaseUrl returns BadRequest.")]
    public async Task UpdateMarketplaceBaseUrl_Invalid_ReturnsBadRequest()
    {
        // Arrange
        var service = new Mock<IUpdateMarketplaceBaseUrlService>();
        service.Setup(s => s.ValidateAndNormalize("ftp://files.example.com"))
            .Returns(new UpdateMarketplaceBaseUrlResult { IsValid = false, ErrorMessage = "Base URL must use http or https" });
        var controller = new UpdateMarketplaceBaseUrlController(service.Object);

        // Act
        var result = await controller.UpdateMarketplaceBaseUrl(new UpdateMarketplaceBaseUrlRequest { BaseUrl = "ftp://files.example.com" }, CancellationToken.None);

        // Assert
        result.Result.ShouldBeOfType<BadRequestObjectResult>();
        service.Verify(s => s.SaveAsync(It.IsAny<string>(), It.IsAny<CancellationToken>()), Times.Never);
    }

    [Fact(DisplayName = "When the base URL is valid, UpdateMarketplaceBaseUrl returns the normalized origin.")]
    public async Task UpdateMarketplaceBaseUrl_Valid_ReturnsOk()
    {
        // Arrange
        var service = new Mock<IUpdateMarketplaceBaseUrlService>();
        service.Setup(s => s.ValidateAndNormalize("https://market.example.com/catalog"))
            .Returns(new UpdateMarketplaceBaseUrlResult { IsValid = true, NormalizedBaseUrl = "https://market.example.com" });
        var controller = new UpdateMarketplaceBaseUrlController(service.Object);

        // Act
        var result = await controller.UpdateMarketplaceBaseUrl(new UpdateMarketplaceBaseUrlRequest { BaseUrl = "https://market.example.com/catalog" }, CancellationToken.None);

        // Assert
        var ok = result.Result.ShouldBeOfType<OkObjectResult>();
        ok.Value.ShouldBeOfType<MarketplaceBaseUrlResponse>().BaseUrl.ShouldBe("https://market.example.com");
        service.Verify(s => s.SaveAsync("https://market.example.com", It.IsAny<CancellationToken>()), Times.Once);
    }
}
