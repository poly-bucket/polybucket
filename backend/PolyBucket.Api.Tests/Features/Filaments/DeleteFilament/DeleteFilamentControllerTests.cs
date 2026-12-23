using System;
using System.Reflection;
using System.Threading;
using System.Threading.Tasks;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Moq;
using PolyBucket.Api.Features.ACL.Authorization;
using PolyBucket.Api.Features.ACL.Domain;
using PolyBucket.Api.Features.Filaments.DeleteFilament.Domain;
using PolyBucket.Api.Features.Filaments.DeleteFilament.Http;
using Shouldly;
using Xunit;

namespace PolyBucket.Api.Tests.Features.Filaments.DeleteFilament;

public class DeleteFilamentControllerTests
{
    [Fact(DisplayName = "The delete filament controller requires ADMIN_SYSTEM_SETTINGS.")]
    public void Controller_ShouldRequireSystemSettingsPermission()
    {
        // Arrange
        var permissionsField = typeof(RequirePermissionAttribute).GetField("_permissions", BindingFlags.NonPublic | BindingFlags.Instance);

        // Act
        var authorizeAttr = typeof(DeleteFilamentController).GetCustomAttribute<AuthorizeAttribute>();
        var permissionAttr = typeof(DeleteFilamentController).GetCustomAttribute<RequirePermissionAttribute>();

        // Assert
        authorizeAttr.ShouldNotBeNull();
        permissionAttr.ShouldNotBeNull();
        var permissions = (string[])permissionsField!.GetValue(permissionAttr!)!;
        permissions.ShouldContain(PermissionConstants.ADMIN_SYSTEM_SETTINGS);
    }

    [Fact(DisplayName = "When deletion succeeds, Delete returns NoContent.")]
    public async Task Delete_Success_ReturnsNoContent()
    {
        // Arrange
        var service = new Mock<IDeleteFilamentService>();
        service.Setup(s => s.DeleteAsync(It.IsAny<DeleteFilamentCommand>(), It.IsAny<CancellationToken>())).ReturnsAsync(true);
        var controller = new DeleteFilamentController(service.Object);

        // Act
        var result = await controller.Delete(Guid.NewGuid());

        // Assert
        result.ShouldBeOfType<NoContentResult>();
    }

    [Fact(DisplayName = "When the filament is missing, Delete returns NotFound.")]
    public async Task Delete_Missing_ReturnsNotFound()
    {
        // Arrange
        var service = new Mock<IDeleteFilamentService>();
        service.Setup(s => s.DeleteAsync(It.IsAny<DeleteFilamentCommand>(), It.IsAny<CancellationToken>())).ReturnsAsync(false);
        var controller = new DeleteFilamentController(service.Object);

        // Act
        var result = await controller.Delete(Guid.NewGuid());

        // Assert
        result.ShouldBeOfType<NotFoundResult>();
    }
}
