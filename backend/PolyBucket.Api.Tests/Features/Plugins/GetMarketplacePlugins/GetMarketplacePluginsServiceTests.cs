using Moq;
using PolyBucket.Api.Features.Plugins.GetMarketplacePlugins.Domain;
using PolyBucket.Api.Features.Plugins.GetMarketplacePlugins.Repository;
using PolyBucket.Api.Features.Plugins.Services;
using Shouldly;

namespace PolyBucket.Api.Tests.Features.Plugins.GetMarketplacePlugins;

public class GetMarketplacePluginsServiceTests
{
    [Fact(DisplayName = "When page or page size is out of range, GetPlugins clamps the values and keeps the filters.")]
    public async Task GetPlugins_ClampsPageAndPageSize()
    {
        // Arrange
        var repository = new Mock<IGetMarketplacePluginsRepository>();
        repository.Setup(r => r.GetPluginsAsync(It.IsAny<int>(), It.IsAny<int>(), It.IsAny<string?>(), It.IsAny<string?>(), It.IsAny<string?>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync(new MarketplacePluginsResponse());
        var service = new GetMarketplacePluginsService(repository.Object);

        // Act
        await service.GetPluginsAsync(0, 0, "themes", "dark", "frontend");
        await service.GetPluginsAsync(2, 101, null, null, null);

        // Assert
        repository.Verify(r => r.GetPluginsAsync(1, 20, "themes", "dark", "frontend", It.IsAny<CancellationToken>()), Times.Once);
        repository.Verify(r => r.GetPluginsAsync(2, 20, null, null, null, It.IsAny<CancellationToken>()), Times.Once);
    }
}
