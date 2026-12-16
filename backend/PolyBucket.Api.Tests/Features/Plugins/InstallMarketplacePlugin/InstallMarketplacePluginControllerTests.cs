using System.Security.Claims;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;
using Moq;
using PolyBucket.Api.Features.Plugins.Domain;
using PolyBucket.Api.Features.Plugins.InstallMarketplacePlugin.Domain;
using PolyBucket.Api.Features.Plugins.InstallMarketplacePlugin.Http;
using Shouldly;

namespace PolyBucket.Api.Tests.Features.Plugins.InstallMarketplacePlugin;

public class InstallMarketplacePluginControllerTests
{
    [Fact(DisplayName = "When the listing is missing, InstallFromMarketplace returns NotFound.")]
    public async Task InstallFromMarketplace_Missing_ReturnsNotFound()
    {
        // Arrange
        var service = new Mock<IInstallMarketplacePluginService>();
        service.Setup(s => s.InstallAsync("missing", It.IsAny<Guid>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync(new InstallMarketplacePluginOutcome { Status = InstallMarketplacePluginStatus.NotFound });
        var controller = Controller(service.Object, Guid.NewGuid());

        // Act
        var result = await controller.InstallFromMarketplace("missing", CancellationToken.None);

        // Assert
        result.Result.ShouldBeOfType<NotFoundObjectResult>();
    }

    [Fact(DisplayName = "When install fails, InstallFromMarketplace returns BadRequest with the result.")]
    public async Task InstallFromMarketplace_Failure_ReturnsBadRequest()
    {
        // Arrange
        var failure = new PluginInstallationResult { Success = false, Message = "failed" };
        var service = new Mock<IInstallMarketplacePluginService>();
        service.Setup(s => s.InstallAsync("sample", It.IsAny<Guid>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync(new InstallMarketplacePluginOutcome { Status = InstallMarketplacePluginStatus.BadRequest, Result = failure });
        var controller = Controller(service.Object, Guid.NewGuid());

        // Act
        var result = await controller.InstallFromMarketplace("sample", CancellationToken.None);

        // Assert
        result.Result.ShouldBeOfType<BadRequestObjectResult>().Value.ShouldBe(failure);
    }

    [Fact(DisplayName = "When install succeeds, InstallFromMarketplace returns Ok.")]
    public async Task InstallFromMarketplace_Success_ReturnsOk()
    {
        // Arrange
        var userId = Guid.NewGuid();
        var installed = new PluginInstallationResult { Success = true, PluginId = "sample" };
        var service = new Mock<IInstallMarketplacePluginService>();
        service.Setup(s => s.InstallAsync("sample", userId, It.IsAny<CancellationToken>()))
            .ReturnsAsync(new InstallMarketplacePluginOutcome { Status = InstallMarketplacePluginStatus.Ok, Result = installed });
        var controller = Controller(service.Object, userId);

        // Act
        var result = await controller.InstallFromMarketplace("sample", CancellationToken.None);

        // Assert
        result.Result.ShouldBeOfType<OkObjectResult>().Value.ShouldBe(installed);
    }

    private static InstallMarketplacePluginController Controller(IInstallMarketplacePluginService service, Guid userId)
    {
        var controller = new InstallMarketplacePluginController(service);
        var identity = new ClaimsIdentity(new[] { new Claim(ClaimTypes.NameIdentifier, userId.ToString()) }, "Test");
        controller.ControllerContext = new ControllerContext
        {
            HttpContext = new DefaultHttpContext { User = new ClaimsPrincipal(identity) }
        };
        return controller;
    }
}
