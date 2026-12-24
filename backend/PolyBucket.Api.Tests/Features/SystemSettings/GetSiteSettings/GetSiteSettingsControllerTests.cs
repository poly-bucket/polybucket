using System.Reflection;
using PolyBucket.Api.Features.ACL.Authorization;
using PolyBucket.Api.Features.ACL.Domain;
using PolyBucket.Api.Features.SystemSettings.GetSiteSettings.Http;
using Shouldly;
using Xunit;

namespace PolyBucket.Api.Tests.Features.SystemSettings.GetSiteSettings;

public class GetSiteSettingsControllerTests
{
    [Fact(DisplayName = "Get site settings requires ADMIN_SYSTEM_SETTINGS permission.")]
    public void GetSiteSettings_RequiresAdminSystemSettingsPermission()
    {
        // Arrange
        var controllerType = typeof(GetSiteSettingsController);

        // Act
        var requirePermission = controllerType.GetCustomAttribute<RequirePermissionAttribute>();

        // Assert
        requirePermission.ShouldNotBeNull();
        requirePermission!.Permissions.ShouldContain(PermissionConstants.ADMIN_SYSTEM_SETTINGS);
    }
}
