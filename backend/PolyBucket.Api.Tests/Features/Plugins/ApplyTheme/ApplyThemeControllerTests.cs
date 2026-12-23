using System.Reflection;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Moq;
using PolyBucket.Api.Features.ACL.Authorization;
using PolyBucket.Api.Features.ACL.Domain;
using PolyBucket.Api.Features.Plugins.ApplyTheme.Domain;
using PolyBucket.Api.Features.Plugins.ApplyTheme.Http;
using PolyBucket.Api.Features.Plugins.Domain;
using Shouldly;

namespace PolyBucket.Api.Tests.Features.Plugins.ApplyTheme;

public class ApplyThemeControllerTests
{
    [Fact(DisplayName = "The apply theme controller requires PLUGIN_CONFIGURE.")]
    public void Controller_ShouldRequirePluginConfigurePermission()
    {
        // Arrange
        var permissionsField = typeof(RequirePermissionAttribute).GetField("_permissions", BindingFlags.NonPublic | BindingFlags.Instance);

        // Act
        var authorizeAttr = typeof(ApplyThemeController).GetCustomAttribute<AuthorizeAttribute>();
        var permissionAttr = typeof(ApplyThemeController).GetCustomAttribute<RequirePermissionAttribute>();

        // Assert
        authorizeAttr.ShouldNotBeNull();
        permissionAttr.ShouldNotBeNull();
        var permissions = (string[])permissionsField!.GetValue(permissionAttr!)!;
        permissions.ShouldContain(PermissionConstants.PLUGIN_CONFIGURE);
    }

    [Fact(DisplayName = "When the plugin id is blank, ApplyTheme returns BadRequest.")]
    public void ApplyTheme_BlankId_ReturnsBadRequest()
    {
        // Arrange
        var service = new Mock<IApplyThemeService>();
        service.Setup(s => s.Apply(" ")).Returns(new ThemeSimpleOutcome<ThemeApplicationResult> { Status = ThemeRequestStatus.BadRequest });
        var controller = new ApplyThemeController(service.Object);

        // Act
        var result = controller.ApplyTheme(" ");

        // Assert
        result.Result.ShouldBeOfType<BadRequestObjectResult>();
    }

    [Fact(DisplayName = "When a theme id is present, ApplyTheme returns Ok.")]
    public void ApplyTheme_AnyId_ReturnsOk()
    {
        // Arrange
        var value = new ThemeApplicationResult { Success = true, Message = "applied" };
        var service = new Mock<IApplyThemeService>();
        service.Setup(s => s.Apply("missing")).Returns(new ThemeSimpleOutcome<ThemeApplicationResult> { Status = ThemeRequestStatus.Ok, Value = value });
        var controller = new ApplyThemeController(service.Object);

        // Act
        var result = controller.ApplyTheme("missing");

        // Assert
        result.Result.ShouldBeOfType<OkObjectResult>().Value.ShouldBe(value);
    }
}
