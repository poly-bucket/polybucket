using System.Threading;
using System.Threading.Tasks;
using Microsoft.AspNetCore.Mvc;
using Moq;
using PolyBucket.Api.Features.Plugins.Domain;
using PolyBucket.Api.Features.Plugins.InstallPlugin.Domain;
using PolyBucket.Api.Features.Plugins.InstallPlugin.Http;
using Shouldly;
using Xunit;

namespace PolyBucket.Api.Tests.Features.Plugins.InstallPlugin;

public class InstallPluginControllerTests
{
    [Fact(DisplayName = "When installation source is missing, InstallPlugin returns BadRequest.")]
    public async Task InstallPlugin_MissingSource_ReturnsBadRequest()
    {
        // Arrange
        var service = new Mock<IInstallPluginService>();
        service.Setup(s => s.InstallAsync(It.IsAny<PluginInstallationRequest>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync(new InstallPluginOutcome { HttpStatus = InstallPluginHttpStatus.BadRequest, ErrorBody = new { message = "Installation source is required" } });
        var controller = new InstallPluginController(service.Object);

        // Act
        var result = await controller.InstallPlugin(new PluginInstallationRequest { Source = " " }, CancellationToken.None);

        // Assert
        result.Result.ShouldBeOfType<BadRequestObjectResult>();
    }

    [Fact(DisplayName = "When the marketplace listing is missing, InstallPlugin returns NotFound.")]
    public async Task InstallPlugin_NotFound_ReturnsNotFound()
    {
        // Arrange
        var service = new Mock<IInstallPluginService>();
        service.Setup(s => s.InstallAsync(It.IsAny<PluginInstallationRequest>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync(new InstallPluginOutcome { HttpStatus = InstallPluginHttpStatus.NotFound, ErrorBody = new { message = "missing" } });
        var controller = new InstallPluginController(service.Object);

        // Act
        var result = await controller.InstallPlugin(new PluginInstallationRequest { Source = "marketplace", PluginId = "missing" }, CancellationToken.None);

        // Assert
        result.Result.ShouldBeOfType<NotFoundObjectResult>();
    }

    [Fact(DisplayName = "When installation succeeds, InstallPlugin returns Ok.")]
    public async Task InstallPlugin_Success_ReturnsOk()
    {
        // Arrange
        var installed = new PluginInstallationResult { Success = true, PluginId = "sample" };
        var service = new Mock<IInstallPluginService>();
        service.Setup(s => s.InstallAsync(It.IsAny<PluginInstallationRequest>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync(new InstallPluginOutcome { HttpStatus = InstallPluginHttpStatus.Ok, Result = installed });
        var controller = new InstallPluginController(service.Object);

        // Act
        var result = await controller.InstallPlugin(new PluginInstallationRequest { Source = "url", Url = "https://example.com/plugin" }, CancellationToken.None);

        // Assert
        result.Result.ShouldBeOfType<OkObjectResult>().Value.ShouldBe(installed);
    }
}
