using Microsoft.AspNetCore.Mvc;
using Moq;
using PolyBucket.Api.Features.Plugins.GetPluginSettings.Domain;
using PolyBucket.Api.Features.Plugins.GetPluginSettings.Http;
using Shouldly;

namespace PolyBucket.Api.Tests.Features.Plugins.GetPluginSettings;

public class GetPluginSettingsControllerTests
{
    [Fact(DisplayName = "When the plugin id is unknown, GetPluginSettings returns NotFound.")]
    public void GetPluginSettings_Missing_ReturnsNotFound()
    {
        // Arrange
        var service = new Mock<IGetPluginSettingsService>();
        service.Setup(s => s.GetSettings("missing")).Returns((PluginSettingsResponse?)null);
        var controller = new GetPluginSettingsController(service.Object);

        // Act
        var result = controller.GetPluginSettings("missing");

        // Assert
        result.Result.ShouldBeOfType<NotFoundObjectResult>();
    }

    [Fact(DisplayName = "When the plugin is loaded, GetPluginSettings returns Ok.")]
    public void GetPluginSettings_Found_ReturnsOk()
    {
        // Arrange
        var expected = new PluginSettingsResponse { PluginId = "sample", PluginName = "Sample" };
        var service = new Mock<IGetPluginSettingsService>();
        service.Setup(s => s.GetSettings("sample")).Returns(expected);
        var controller = new GetPluginSettingsController(service.Object);

        // Act
        var result = controller.GetPluginSettings("sample");

        // Assert
        result.Result.ShouldBeOfType<OkObjectResult>().Value.ShouldBe(expected);
    }
}
