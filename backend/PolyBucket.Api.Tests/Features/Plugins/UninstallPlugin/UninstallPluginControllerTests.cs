using System.Reflection;
using System.Threading;
using System.Threading.Tasks;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Moq;
using PolyBucket.Api.Features.ACL.Authorization;
using PolyBucket.Api.Features.ACL.Domain;
using PolyBucket.Api.Features.Plugins.UninstallPlugin.Domain;
using PolyBucket.Api.Features.Plugins.UninstallPlugin.Http;
using Shouldly;
using Xunit;

namespace PolyBucket.Api.Tests.Features.Plugins.UninstallPlugin;

public class UninstallPluginControllerTests
{
    [Fact(DisplayName = "The uninstall plugin controller requires PLUGIN_MANAGE.")]
    public void Controller_ShouldRequirePluginManagePermission()
    {
        // Arrange
        var permissionsField = typeof(RequirePermissionAttribute).GetField("_permissions", BindingFlags.NonPublic | BindingFlags.Instance);

        // Act
        var authorizeAttr = typeof(UninstallPluginController).GetCustomAttribute<AuthorizeAttribute>();
        var permissionAttr = typeof(UninstallPluginController).GetCustomAttribute<RequirePermissionAttribute>();

        // Assert
        authorizeAttr.ShouldNotBeNull();
        permissionAttr.ShouldNotBeNull();
        var permissions = (string[])permissionsField!.GetValue(permissionAttr!)!;
        permissions.ShouldContain(PermissionConstants.PLUGIN_MANAGE);
    }

    [Fact(DisplayName = "When plugin id is empty, UninstallPlugin returns BadRequest.")]
    public async Task UninstallPlugin_EmptyId_ReturnsBadRequest()
    {
        // Arrange
        var service = new Mock<IUninstallPluginService>();
        service.Setup(s => s.UninstallAsync(" ", It.IsAny<CancellationToken>()))
            .ReturnsAsync(new UninstallPluginOutcome { Status = UninstallPluginStatus.BadRequest, PluginId = " " });
        var controller = new UninstallPluginController(service.Object);

        // Act
        var result = await controller.UninstallPlugin(" ", CancellationToken.None);

        // Assert
        result.ShouldBeOfType<BadRequestObjectResult>();
    }

    [Fact(DisplayName = "When the plugin is missing, UninstallPlugin returns NotFound.")]
    public async Task UninstallPlugin_Missing_ReturnsNotFound()
    {
        // Arrange
        var service = new Mock<IUninstallPluginService>();
        service.Setup(s => s.UninstallAsync("missing", It.IsAny<CancellationToken>()))
            .ReturnsAsync(new UninstallPluginOutcome { Status = UninstallPluginStatus.NotFound, PluginId = "missing" });
        var controller = new UninstallPluginController(service.Object);

        // Act
        var result = await controller.UninstallPlugin("missing", CancellationToken.None);

        // Assert
        result.ShouldBeOfType<NotFoundObjectResult>();
    }

    [Fact(DisplayName = "When the plugin is removed, UninstallPlugin returns Ok.")]
    public async Task UninstallPlugin_Success_ReturnsOk()
    {
        // Arrange
        var service = new Mock<IUninstallPluginService>();
        service.Setup(s => s.UninstallAsync("sample", It.IsAny<CancellationToken>()))
            .ReturnsAsync(new UninstallPluginOutcome { Status = UninstallPluginStatus.Ok, PluginId = "sample" });
        var controller = new UninstallPluginController(service.Object);

        // Act
        var result = await controller.UninstallPlugin("sample", CancellationToken.None);

        // Assert
        result.ShouldBeOfType<OkObjectResult>();
    }
}
