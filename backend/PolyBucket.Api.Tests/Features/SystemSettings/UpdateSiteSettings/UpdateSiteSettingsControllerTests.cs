using System.Reflection;
using System.Threading;
using System.Threading.Tasks;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Moq;
using PolyBucket.Api.Features.ACL.Authorization;
using PolyBucket.Api.Features.ACL.Domain;
using PolyBucket.Api.Features.SystemSettings.UpdateSiteSettings.Domain;
using PolyBucket.Api.Features.SystemSettings.UpdateSiteSettings.Http;
using Shouldly;
using Xunit;

namespace PolyBucket.Api.Tests.Features.SystemSettings.UpdateSiteSettings;

public class UpdateSiteSettingsControllerTests
{
    [Fact(DisplayName = "The update site settings controller requires ADMIN_SYSTEM_SETTINGS.")]
    public void Controller_ShouldRequireSystemSettingsPermission()
    {
        // Arrange
        var permissionsField = typeof(RequirePermissionAttribute).GetField("_permissions", BindingFlags.NonPublic | BindingFlags.Instance);

        // Act
        var authorizeAttr = typeof(UpdateSiteSettingsController).GetCustomAttribute<AuthorizeAttribute>();
        var permissionAttr = typeof(UpdateSiteSettingsController).GetCustomAttribute<RequirePermissionAttribute>();

        // Assert
        authorizeAttr.ShouldNotBeNull();
        permissionAttr.ShouldNotBeNull();
        var permissions = (string[])permissionsField!.GetValue(permissionAttr!)!;
        permissions.ShouldContain(PermissionConstants.ADMIN_SYSTEM_SETTINGS);
    }

    [Fact(DisplayName = "When site settings update succeeds, UpdateSiteSettings returns Ok.")]
    public async Task UpdateSiteSettings_Success_ReturnsOk()
    {
        // Arrange
        var service = new Mock<IUpdateSiteSettingsService>();
        service.Setup(s => s.UpdateSiteSettingsAsync(It.IsAny<UpdateSiteSettingsCommand>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync(new UpdateSiteSettingsResponse { Success = true, Message = "ok" });
        var controller = new UpdateSiteSettingsController(service.Object);
        var command = new UpdateSiteSettingsCommand
        {
            SiteName = "Site",
            ContactEmail = "admin@test.com",
            AllowedFileTypes = ".stl,.obj",
            DisableEmailSettings = true
        };
        command.IsValid(out _).ShouldBeTrue();

        // Act
        var result = await controller.UpdateSiteSettings(command, CancellationToken.None);

        // Assert
        result.Result.ShouldBeOfType<OkObjectResult>();
    }
}