using Moq;
using PolyBucket.Api.Features.Plugins.GetMarketplaceBaseUrl.Domain;
using PolyBucket.Api.Features.Plugins.GetMarketplaceBaseUrl.Repository;
using Shouldly;

namespace PolyBucket.Api.Tests.Features.Plugins.GetMarketplaceBaseUrl;

public class GetMarketplaceBaseUrlServiceTests
{
    [Fact(DisplayName = "When a base URL is stored, GetBaseUrl returns that origin.")]
    public async Task GetBaseUrl_Stored_ReturnsOrigin()
    {
        // Arrange
        var repository = new Mock<IGetMarketplaceBaseUrlRepository>();
        repository.Setup(r => r.GetBaseUrlAsync(It.IsAny<CancellationToken>())).ReturnsAsync("https://market.example.com");
        var service = new GetMarketplaceBaseUrlService(repository.Object);

        // Act
        var result = await service.GetBaseUrlAsync();

        // Assert
        result.ShouldBe("https://market.example.com");
    }

    [Fact(DisplayName = "When no base URL is stored, GetBaseUrl returns an empty string.")]
    public async Task GetBaseUrl_Missing_ReturnsEmpty()
    {
        // Arrange
        var repository = new Mock<IGetMarketplaceBaseUrlRepository>();
        repository.Setup(r => r.GetBaseUrlAsync(It.IsAny<CancellationToken>())).ReturnsAsync((string?)null);
        var service = new GetMarketplaceBaseUrlService(repository.Object);

        // Act
        var result = await service.GetBaseUrlAsync();

        // Assert
        result.ShouldBe(string.Empty);
    }
}
