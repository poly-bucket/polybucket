using Microsoft.Extensions.Logging.Abstractions;
using Moq;
using PolyBucket.Api.Features.Plugins.Domain;
using PolyBucket.Api.Features.Plugins.InstallPlugin.Domain;
using PolyBucket.Api.Features.Plugins.InstallPlugin.Repository;
using PolyBucket.Api.Features.Plugins.Services;
using Shouldly;

namespace PolyBucket.Api.Tests.Features.Plugins.InstallPlugin;

public class InstallPluginServiceTests
{
    [Fact(DisplayName = "When the source is blank, Install returns BadRequest.")]
    public async Task Install_BlankSource_ReturnsBadRequest()
    {
        // Arrange
        var service = Service(out _);

        // Act
        var result = await service.InstallAsync(new PluginInstallationRequest { Source = " " }, Guid.NewGuid());

        // Assert
        result.HttpStatus.ShouldBe(InstallPluginHttpStatus.BadRequest);
    }

    [Fact(DisplayName = "When the source is unknown, Install returns BadRequest.")]
    public async Task Install_UnknownSource_ReturnsBadRequest()
    {
        // Arrange
        var service = Service(out _);

        // Act
        var result = await service.InstallAsync(new PluginInstallationRequest { Source = "ftp" }, Guid.NewGuid());

        // Assert
        result.HttpStatus.ShouldBe(InstallPluginHttpStatus.BadRequest);
    }

    [Fact(DisplayName = "When a URL install has no URL, Install returns BadRequest.")]
    public async Task Install_UrlWithoutUrl_ReturnsBadRequest()
    {
        // Arrange
        var service = Service(out var repository);

        // Act
        var result = await service.InstallAsync(new PluginInstallationRequest { Source = "url" }, Guid.NewGuid());

        // Assert
        result.HttpStatus.ShouldBe(InstallPluginHttpStatus.BadRequest);
        repository.Verify(r => r.InstallFromUrlAsync(It.IsAny<string>(), It.IsAny<CancellationToken>()), Times.Never);
    }

    [Fact(DisplayName = "When a GitHub install has no URL, Install returns BadRequest.")]
    public async Task Install_GitHubWithoutUrl_ReturnsBadRequest()
    {
        // Arrange
        var service = Service(out var repository);

        // Act
        var result = await service.InstallAsync(new PluginInstallationRequest { Source = "github" }, Guid.NewGuid());

        // Assert
        result.HttpStatus.ShouldBe(InstallPluginHttpStatus.BadRequest);
        repository.Verify(r => r.InstallFromGitHubAsync(It.IsAny<string>(), It.IsAny<string?>(), It.IsAny<CancellationToken>()), Times.Never);
    }

    [Fact(DisplayName = "When a marketplace install has no plugin id, Install returns BadRequest.")]
    public async Task Install_MarketplaceWithoutId_ReturnsBadRequest()
    {
        // Arrange
        var service = Service(out _);

        // Act
        var result = await service.InstallAsync(new PluginInstallationRequest { Source = "marketplace" }, Guid.NewGuid());

        // Assert
        result.HttpStatus.ShouldBe(InstallPluginHttpStatus.BadRequest);
    }

    [Fact(DisplayName = "When the marketplace listing is missing, Install returns NotFound.")]
    public async Task Install_UnknownMarketplace_ReturnsNotFound()
    {
        // Arrange
        var service = Service(out var repository);
        repository.Setup(r => r.GetMarketplacePluginDetailsAsync("missing", It.IsAny<CancellationToken>()))
            .ReturnsAsync((MarketplacePluginDetails?)null);

        // Act
        var result = await service.InstallAsync(new PluginInstallationRequest { Source = "marketplace", PluginId = "missing" }, Guid.NewGuid());

        // Assert
        result.HttpStatus.ShouldBe(InstallPluginHttpStatus.NotFound);
    }

    [Fact(DisplayName = "When the repository install fails, Install returns BadRequest.")]
    public async Task Install_RepositoryFailure_ReturnsBadRequest()
    {
        // Arrange
        var service = Service(out var repository);
        repository.Setup(r => r.InstallFromUrlAsync("https://example.com/plugin", It.IsAny<CancellationToken>()))
            .ReturnsAsync(new PluginInstallationResult { Success = false, Message = "download failed" });

        // Act
        var result = await service.InstallAsync(new PluginInstallationRequest { Source = "url", Url = "https://example.com/plugin" }, Guid.NewGuid());

        // Assert
        result.HttpStatus.ShouldBe(InstallPluginHttpStatus.BadRequest);
        result.Result.ShouldNotBeNull();
        result.Result.Success.ShouldBeFalse();
    }

    [Fact(DisplayName = "When the repository install succeeds, Install returns Ok.")]
    public async Task Install_Success_ReturnsOk()
    {
        // Arrange
        var service = Service(out var repository);
        repository.Setup(r => r.InstallFromUrlAsync("https://example.com/plugin", It.IsAny<CancellationToken>()))
            .ReturnsAsync(new PluginInstallationResult { Success = true, PluginId = "sample" });

        // Act
        var result = await service.InstallAsync(new PluginInstallationRequest { Source = "url", Url = "https://example.com/plugin" }, Guid.NewGuid());

        // Assert
        result.HttpStatus.ShouldBe(InstallPluginHttpStatus.Ok);
        result.Result.ShouldNotBeNull();
        result.Result.PluginId.ShouldBe("sample");
    }

    private static InstallPluginService Service(out Mock<IInstallPluginRepository> repository)
    {
        repository = new Mock<IInstallPluginRepository>();
        return new InstallPluginService(repository.Object, NullLogger<InstallPluginService>.Instance);
    }
}
