using Moq;
using PolyBucket.Api.Features.Plugins.UninstallPlugin.Domain;
using PolyBucket.Api.Features.Plugins.UninstallPlugin.Repository;
using Shouldly;

namespace PolyBucket.Api.Tests.Features.Plugins.UninstallPlugin;

public class UninstallPluginServiceTests
{
    [Fact(DisplayName = "When the plugin id is blank, Uninstall returns BadRequest.")]
    public async Task Uninstall_BlankId_ReturnsBadRequest()
    {
        // Arrange
        var repository = new Mock<IUninstallPluginRepository>();
        var service = new UninstallPluginService(repository.Object);

        // Act
        var result = await service.UninstallAsync(" ");

        // Assert
        result.Status.ShouldBe(UninstallPluginStatus.BadRequest);
        repository.Verify(r => r.UninstallPluginAsync(It.IsAny<string>(), It.IsAny<CancellationToken>()), Times.Never);
    }

    [Fact(DisplayName = "When the repository does not remove the plugin, Uninstall returns NotFound.")]
    public async Task Uninstall_Missing_ReturnsNotFound()
    {
        // Arrange
        var repository = new Mock<IUninstallPluginRepository>();
        repository.Setup(r => r.UninstallPluginAsync("missing", It.IsAny<CancellationToken>())).ReturnsAsync(false);
        var service = new UninstallPluginService(repository.Object);

        // Act
        var result = await service.UninstallAsync("missing");

        // Assert
        result.Status.ShouldBe(UninstallPluginStatus.NotFound);
    }

    [Fact(DisplayName = "When the repository removes the plugin, Uninstall returns Ok.")]
    public async Task Uninstall_Found_ReturnsOk()
    {
        // Arrange
        var repository = new Mock<IUninstallPluginRepository>();
        repository.Setup(r => r.UninstallPluginAsync("sample", It.IsAny<CancellationToken>())).ReturnsAsync(true);
        var service = new UninstallPluginService(repository.Object);

        // Act
        var result = await service.UninstallAsync("sample");

        // Assert
        result.Status.ShouldBe(UninstallPluginStatus.Ok);
    }
}
