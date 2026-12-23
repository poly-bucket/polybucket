using System.Reflection;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Moq;
using PolyBucket.Api.Features.ACL.Authorization;
using PolyBucket.Api.Features.ACL.Domain;
using PolyBucket.Api.Features.Plugins.ApplyTheme.Domain;
using PolyBucket.Api.Features.Plugins.Domain;
using PolyBucket.Api.Features.Plugins.UpdateThemeSettings.Domain;
using PolyBucket.Api.Features.Plugins.UpdateThemeSettings.Http;
using Shouldly;

namespace PolyBucket.Api.Tests.Features.Plugins.UpdateThemeSettings;

public class UpdateThemeSettingsControllerTests
{
    [Fact(DisplayName = "The update theme settings controller requires PLUGIN_CONFIGURE.")]
    public void Controller_ShouldRequirePluginConfigurePermission()
    {
        // Arrange
        var permissionsField = typeof(RequirePermissionAttribute).GetField("_permissions", BindingFlags.NonPublic | BindingFlags.Instance);

        // Act
        var authorizeAttr = typeof(UpdateThemeSettingsController).GetCustomAttribute<AuthorizeAttribute>();
        var permissionAttr = typeof(UpdateThemeSettingsController).GetCustomAttribute<RequirePermissionAttribute>();

        // Assert
        authorizeAttr.ShouldNotBeNull();
        permissionAttr.ShouldNotBeNull();
        var permissions = (string[])permissionsField!.GetValue(permissionAttr!)!;
        permissions.ShouldContain(PermissionConstants.PLUGIN_CONFIGURE);
    }

    [Fact(DisplayName = "When theme settings are rejected, UpdateThemeSettings returns BadRequest.")]
    public async Task UpdateThemeSettings_Rejected_ReturnsBadRequest()
    {
        // Arrange
        var value = new ThemeApplicationResult { Success = false, Message = "Theme from plugin missing is not currently active" };
        var service = new Mock<IUpdateThemeSettingsService>();
        service.Setup(s => s.UpdateAsync("missing", It.IsAny<ThemeSettings>()))
            .ReturnsAsync(new ThemeSimpleOutcome<ThemeApplicationResult> { Status = ThemeRequestStatus.BadRequest, Value = value });
        var controller = new UpdateThemeSettingsController(service.Object);

        // Act
        var result = await controller.UpdateThemeSettings("missing", new ThemeSettings());

        // Assert
        result.Result.ShouldBeOfType<BadRequestObjectResult>().Value.ShouldBe(value);
    }

    [Fact(DisplayName = "When theme settings are saved, UpdateThemeSettings returns Ok.")]
    public async Task UpdateThemeSettings_Saved_ReturnsOk()
    {
        // Arrange
        var value = new ThemeApplicationResult { Success = true };
        var service = new Mock<IUpdateThemeSettingsService>();
        service.Setup(s => s.UpdateAsync("sample", It.IsAny<ThemeSettings>()))
            .ReturnsAsync(new ThemeSimpleOutcome<ThemeApplicationResult> { Status = ThemeRequestStatus.Ok, Value = value });
        var controller = new UpdateThemeSettingsController(service.Object);

        // Act
        var result = await controller.UpdateThemeSettings("sample", new ThemeSettings());

        // Assert
        result.Result.ShouldBeOfType<OkObjectResult>().Value.ShouldBe(value);
    }
}
