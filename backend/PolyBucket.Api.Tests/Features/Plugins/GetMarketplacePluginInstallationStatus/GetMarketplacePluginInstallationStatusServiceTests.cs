using Moq;
using PolyBucket.Api.Features.Plugins.Domain;
using PolyBucket.Api.Features.Plugins.GetMarketplacePluginInstallationStatus.Domain;
using PolyBucket.Api.Features.Plugins.GetMarketplacePluginInstallationStatus.Repository;
using Shouldly;

namespace PolyBucket.Api.Tests.Features.Plugins.GetMarketplacePluginInstallationStatus;

public class GetMarketplacePluginInstallationStatusServiceTests
{
    [Fact(DisplayName = "When the plugin is not installed, GetStatus returns IsInstalled false.")]
    public async Task GetStatus_Unknown_ReturnsNotInstalled()
    {
        // Arrange
        var repository = new Mock<IGetMarketplacePluginInstallationStatusRepository>();
        repository.Setup(r => r.GetInstalledPluginsAsync(It.IsAny<CancellationToken>())).ReturnsAsync(new List<InstalledPlugin>());
        var service = new GetMarketplacePluginInstallationStatusService(repository.Object);

        // Act
        var result = await service.GetStatusAsync("missing");

        // Assert
        result.PluginId.ShouldBe("missing");
        result.IsInstalled.ShouldBeFalse();
        result.InstalledVersion.ShouldBeNull();
        result.InstalledAt.ShouldBeNull();
    }

    [Fact(DisplayName = "When the plugin is installed, GetStatus returns the version and time.")]
    public async Task GetStatus_Installed_ReturnsVersion()
    {
        // Arrange
        var installedAt = new DateTime(2026, 1, 2, 3, 4, 5, DateTimeKind.Utc);
        var repository = new Mock<IGetMarketplacePluginInstallationStatusRepository>();
        repository.Setup(r => r.GetInstalledPluginsAsync(It.IsAny<CancellationToken>())).ReturnsAsync(new List<InstalledPlugin>
        {
            new() { Id = "sample", Version = "1.2.3", InstalledAt = installedAt }
        });
        var service = new GetMarketplacePluginInstallationStatusService(repository.Object);

        // Act
        var result = await service.GetStatusAsync("sample");

        // Assert
        result.IsInstalled.ShouldBeTrue();
        result.InstalledVersion.ShouldBe("1.2.3");
        result.InstalledAt.ShouldBe(installedAt);
    }
}
