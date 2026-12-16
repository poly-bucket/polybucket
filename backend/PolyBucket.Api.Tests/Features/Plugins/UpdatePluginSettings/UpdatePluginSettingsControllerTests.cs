using Microsoft.AspNetCore.Mvc;
using Moq;
using PolyBucket.Api.Features.Plugins.UpdatePluginSettings.Domain;
using PolyBucket.Api.Features.Plugins.UpdatePluginSettings.Http;
using Shouldly;

namespace PolyBucket.Api.Tests.Features.Plugins.UpdatePluginSettings;

public class UpdatePluginSettingsControllerTests
{
    [Fact(DisplayName = "When the plugin id is unknown, UpdatePluginSettings returns NotFound.")]
    public void UpdatePluginSettings_Missing_ReturnsNotFound()
    {
        // Arrange
        var service = new Mock<IUpdatePluginSettingsService>();
        service.Setup(s => s.UpdateSettings("missing", It.IsAny<UpdatePluginSettingsRequest>())).Returns((UpdatePluginSettingsResponse?)null);
        var controller = new UpdatePluginSettingsController(service.Object);

        // Act
        var result = controller.UpdatePluginSettings("missing", new UpdatePluginSettingsRequest());

        // Assert
        result.Result.ShouldBeOfType<NotFoundObjectResult>();
    }

    [Fact(DisplayName = "When settings fail validation, UpdatePluginSettings returns BadRequest.")]
    public void UpdatePluginSettings_Invalid_ReturnsBadRequest()
    {
        // Arrange
        var response = new UpdatePluginSettingsResponse { Success = false, Message = "Settings validation failed" };
        var service = new Mock<IUpdatePluginSettingsService>();
        service.Setup(s => s.UpdateSettings("sample", It.IsAny<UpdatePluginSettingsRequest>())).Returns(response);
        var controller = new UpdatePluginSettingsController(service.Object);

        // Act
        var result = controller.UpdatePluginSettings("sample", new UpdatePluginSettingsRequest());

        // Assert
        result.Result.ShouldBeOfType<BadRequestObjectResult>().Value.ShouldBe(response);
    }

    [Fact(DisplayName = "When settings are valid, UpdatePluginSettings returns Ok.")]
    public void UpdatePluginSettings_Valid_ReturnsOk()
    {
        // Arrange
        var response = new UpdatePluginSettingsResponse { Success = true };
        var service = new Mock<IUpdatePluginSettingsService>();
        service.Setup(s => s.UpdateSettings("sample", It.IsAny<UpdatePluginSettingsRequest>())).Returns(response);
        var controller = new UpdatePluginSettingsController(service.Object);

        // Act
        var result = controller.UpdatePluginSettings("sample", new UpdatePluginSettingsRequest());

        // Assert
        result.Result.ShouldBeOfType<OkObjectResult>().Value.ShouldBe(response);
    }
}
