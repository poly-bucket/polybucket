using Microsoft.AspNetCore.Mvc;
using Moq;
using PolyBucket.Api.Features.Plugins.GetPluginHealth.Domain;
using PolyBucket.Api.Features.Plugins.GetPluginHealth.Http;
using Shouldly;

namespace PolyBucket.Api.Tests.Features.Plugins.GetPluginHealth;

public class GetPluginHealthControllerTests
{
    [Fact(DisplayName = "When health is read, GetPluginHealth returns Ok with the service payload.")]
    public async Task GetPluginHealth_ReturnsOk()
    {
        // Arrange
        var expected = new GetPluginHealthResponse { TotalPlugins = 0, Plugins = Array.Empty<GetPluginHealthPluginSummary>() };
        var service = new Mock<IGetPluginHealthService>();
        service.Setup(s => s.GetHealthAsync(It.IsAny<CancellationToken>())).ReturnsAsync(expected);
        var controller = new GetPluginHealthController(service.Object);

        // Act
        var result = await controller.GetPluginHealth(CancellationToken.None);

        // Assert
        result.Result.ShouldBeOfType<OkObjectResult>().Value.ShouldBe(expected);
    }
}
