using Moq;
using PolyBucket.Api.Features.Plugins.GetMarketplaceCategories.Domain;
using PolyBucket.Api.Features.Plugins.GetMarketplaceCategories.Repository;
using PolyBucket.Api.Features.Plugins.Services;
using Shouldly;

namespace PolyBucket.Api.Tests.Features.Plugins.GetMarketplaceCategories;

public class GetMarketplaceCategoriesServiceTests
{
    [Fact(DisplayName = "When categories are requested, GetCategories returns the repository list.")]
    public async Task GetCategories_ReturnsRepositoryList()
    {
        // Arrange
        var categories = new List<MarketplaceCategory> { new() { Id = "themes", Name = "Themes" } };
        var repository = new Mock<IGetMarketplaceCategoriesRepository>();
        repository.Setup(r => r.GetCategoriesAsync(It.IsAny<CancellationToken>())).ReturnsAsync(categories);
        var service = new GetMarketplaceCategoriesService(repository.Object);

        // Act
        var result = await service.GetCategoriesAsync();

        // Assert
        result.ShouldBe(categories);
    }
}
