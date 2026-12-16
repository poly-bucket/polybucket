using Microsoft.AspNetCore.Mvc;
using Moq;
using PolyBucket.Api.Features.Plugins.UpdatePluginStatus.Domain;
using PolyBucket.Api.Features.Plugins.UpdatePluginStatus.Http;
using Shouldly;

namespace PolyBucket.Api.Tests.Features.Plugins.UpdatePluginStatus;

public class UpdatePluginStatusControllerTests
{
    [Fact(DisplayName = "When the plugin id is unknown, UpdatePluginStatus returns NotFound.")]
    public void UpdatePluginStatus_Missing_ReturnsNotFound()
    {
        // Arrange
        var service = new Mock<IUpdatePluginStatusService>();
        service.Setup(s => s.UpdateStatus("missing", It.IsAny<UpdatePluginStatusRequest>())).Returns((PluginStatusResponse?)null);
        var controller = new UpdatePluginStatusController(service.Object);

        // Act
        var result = controller.UpdatePluginStatus("missing", new UpdatePluginStatusRequest { Enabled = false });

        // Assert
        result.Result.ShouldBeOfType<NotFoundObjectResult>();
    }

    [Fact(DisplayName = "When the plugin cannot be disabled, UpdatePluginStatus returns BadRequest.")]
    public void UpdatePluginStatus_Locked_ReturnsBadRequest()
    {
        // Arrange
        var response = new PluginStatusResponse { Success = false, Message = "This plugin cannot be disabled", CurrentStatus = "Active" };
        var service = new Mock<IUpdatePluginStatusService>();
        service.Setup(s => s.UpdateStatus("locked", It.IsAny<UpdatePluginStatusRequest>())).Returns(response);
        var controller = new UpdatePluginStatusController(service.Object);

        // Act
        var result = controller.UpdatePluginStatus("locked", new UpdatePluginStatusRequest { Enabled = false });

        // Assert
        var badRequest = result.Result.ShouldBeOfType<BadRequestObjectResult>();
        badRequest.Value.ShouldBeOfType<PluginStatusResponse>().Message.ShouldContain("cannot be disabled");
    }

    [Fact(DisplayName = "When the plugin is enabled, UpdatePluginStatus returns Ok.")]
    public void UpdatePluginStatus_Enabled_ReturnsOk()
    {
        // Arrange
        var response = new PluginStatusResponse { Success = true, CurrentStatus = "Active" };
        var service = new Mock<IUpdatePluginStatusService>();
        service.Setup(s => s.UpdateStatus("sample", It.IsAny<UpdatePluginStatusRequest>())).Returns(response);
        var controller = new UpdatePluginStatusController(service.Object);

        // Act
        var result = controller.UpdatePluginStatus("sample", new UpdatePluginStatusRequest { Enabled = true });

        // Assert
        result.Result.ShouldBeOfType<OkObjectResult>().Value.ShouldBe(response);
    }
}
