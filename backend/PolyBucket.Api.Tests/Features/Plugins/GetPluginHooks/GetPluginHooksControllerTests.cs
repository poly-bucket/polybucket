using Microsoft.AspNetCore.Mvc;
using Moq;
using PolyBucket.Api.Features.Plugins.GetPluginHooks.Domain;
using PolyBucket.Api.Features.Plugins.GetPluginHooks.Http;
using Shouldly;

namespace PolyBucket.Api.Tests.Features.Plugins.GetPluginHooks;

public class GetPluginHooksControllerTests
{
    [Fact(DisplayName = "When hooks are listed, GetPluginHooks returns Ok with the service payload.")]
    public void GetPluginHooks_ReturnsOk()
    {
        // Arrange
        var expected = new GetPluginHooksResponse { TotalHooks = 0, TotalExtensionPoints = 0 };
        var service = new Mock<IGetPluginHooksService>();
        service.Setup(s => s.GetHooks()).Returns(expected);
        var controller = new GetPluginHooksController(service.Object);

        // Act
        var result = controller.GetPluginHooks();

        // Assert
        result.Result.ShouldBeOfType<OkObjectResult>().Value.ShouldBe(expected);
    }
}
