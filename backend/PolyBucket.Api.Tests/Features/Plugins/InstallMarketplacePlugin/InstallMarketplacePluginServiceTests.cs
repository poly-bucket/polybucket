using Moq;
using PolyBucket.Api.Features.Plugins.Domain;
using PolyBucket.Api.Features.Plugins.InstallMarketplacePlugin.Domain;
using PolyBucket.Api.Features.Plugins.InstallMarketplacePlugin.Repository;
using PolyBucket.Api.Features.Plugins.Services;
using Shouldly;

namespace PolyBucket.Api.Tests.Features.Plugins.InstallMarketplacePlugin;

public class InstallMarketplacePluginServiceTests
{
    [Fact(DisplayName = "When the plugin id is blank, Install returns BadRequest.")]
    public async Task Install_BlankId_ReturnsBadRequest()
    {
        // Arrange
        var service = Service(out var repository);

        // Act
        var result = await service.InstallAsync(" ", Guid.NewGuid());

        // Assert
        result.Status.ShouldBe(InstallMarketplacePluginStatus.BadRequest);
        repository.Verify(r => r.GetPluginDetailsAsync(It.IsAny<string>(), It.IsAny<CancellationToken>()), Times.Never);
    }

    [Fact(DisplayName = "When the listing is missing, Install returns NotFound.")]
    public async Task Install_MissingListing_ReturnsNotFound()
    {
        // Arrange
        var service = Service(out var repository);
        repository.Setup(r => r.GetPluginDetailsAsync("missing", It.IsAny<CancellationToken>())).ReturnsAsync((MarketplacePluginDetails?)null);

        // Act
        var result = await service.InstallAsync("missing", Guid.NewGuid());

        // Assert
        result.Status.ShouldBe(InstallMarketplacePluginStatus.NotFound);
    }

    [Fact(DisplayName = "When install fails, Install returns BadRequest.")]
    public async Task Install_Failure_ReturnsBadRequest()
    {
        // Arrange
        var service = Service(out var repository);
        var listing = new MarketplacePluginDetails { Id = "sample", Version = "1.0.0" };
        repository.Setup(r => r.GetPluginDetailsAsync("sample", It.IsAny<CancellationToken>())).ReturnsAsync(listing);
        repository.Setup(r => r.InstallFromMarketplaceAsync(listing, It.IsAny<CancellationToken>()))
            .ReturnsAsync(new PluginInstallationResult { Success = false });

        // Act
        var result = await service.InstallAsync("sample", Guid.NewGuid());

        // Assert
        result.Status.ShouldBe(InstallMarketplacePluginStatus.BadRequest);
        repository.Verify(r => r.RecordInstallationAsync(It.IsAny<string>(), It.IsAny<string>(), It.IsAny<Guid>(), It.IsAny<CancellationToken>()), Times.Never);
    }

    [Fact(DisplayName = "When install succeeds, Install records the caller.")]
    public async Task Install_Success_RecordsUser()
    {
        // Arrange
        var userId = Guid.NewGuid();
        var service = Service(out var repository);
        var listing = new MarketplacePluginDetails { Id = "sample", Version = "1.0.0" };
        repository.Setup(r => r.GetPluginDetailsAsync("sample", It.IsAny<CancellationToken>())).ReturnsAsync(listing);
        repository.Setup(r => r.InstallFromMarketplaceAsync(listing, It.IsAny<CancellationToken>()))
            .ReturnsAsync(new PluginInstallationResult { Success = true, Version = "1.0.0" });

        // Act
        var result = await service.InstallAsync("sample", userId);

        // Assert
        result.Status.ShouldBe(InstallMarketplacePluginStatus.Ok);
        repository.Verify(r => r.RecordInstallationAsync("sample", "1.0.0", userId, It.IsAny<CancellationToken>()), Times.Once);
    }

    private static InstallMarketplacePluginService Service(out Mock<IInstallMarketplacePluginRepository> repository)
    {
        repository = new Mock<IInstallMarketplacePluginRepository>();
        return new InstallMarketplacePluginService(repository.Object);
    }
}
