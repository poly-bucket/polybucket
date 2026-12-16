using Microsoft.AspNetCore.Mvc;
using Moq;
using PolyBucket.Api.Features.Plugins.GetMarketplacePluginInstallationStatus.Domain;
using PolyBucket.Api.Features.Plugins.GetMarketplacePluginInstallationStatus.Http;
using Shouldly;

namespace PolyBucket.Api.Tests.Features.Plugins.GetMarketplacePluginInstallationStatus;

public class GetMarketplacePluginInstallationStatusControllerTests
{
    [Fact(DisplayName = "When installation status is read, the controller returns Ok.")]
    public async Task GetPluginInstallationStatus_ReturnsOk()
    {
        // Arrange
        var expected = new GetMarketplacePluginInstallationStatusResponse { PluginId = "missing", IsInstalled = false };
        var service = new Mock<IGetMarketplacePluginInstallationStatusService>();
        service.Setup(s => s.GetStatusAsync("missing", It.IsAny<CancellationToken>())).ReturnsAsync(expected);
        var controller = new GetMarketplacePluginInstallationStatusController(service.Object);

        // Act
        var result = await controller.GetPluginInstallationStatus("missing", CancellationToken.None);

        // Assert
        result.Result.ShouldBeOfType<OkObjectResult>().Value.ShouldBe(expected);
    }
}
