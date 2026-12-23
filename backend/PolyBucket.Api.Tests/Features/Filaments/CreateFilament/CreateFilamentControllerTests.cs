using System.Reflection;
using System.Threading;
using System.Threading.Tasks;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Moq;
using PolyBucket.Api.Features.ACL.Authorization;
using PolyBucket.Api.Features.ACL.Domain;
using PolyBucket.Api.Features.Filaments.CreateFilament.Domain;
using PolyBucket.Api.Features.Filaments.CreateFilament.Http;
using PolyBucket.Database.Entities.Printers.Enums;
using Shouldly;
using Xunit;

namespace PolyBucket.Api.Tests.Features.Filaments.CreateFilament;

public class CreateFilamentControllerTests
{
    [Fact(DisplayName = "The create filament controller requires ADMIN_SYSTEM_SETTINGS.")]
    public void Controller_ShouldRequireSystemSettingsPermission()
    {
        // Arrange
        var permissionsField = typeof(RequirePermissionAttribute).GetField("_permissions", BindingFlags.NonPublic | BindingFlags.Instance);

        // Act
        var authorizeAttr = typeof(CreateFilamentController).GetCustomAttribute<AuthorizeAttribute>();
        var permissionAttr = typeof(CreateFilamentController).GetCustomAttribute<RequirePermissionAttribute>();

        // Assert
        authorizeAttr.ShouldNotBeNull();
        permissionAttr.ShouldNotBeNull();
        var permissions = (string[])permissionsField!.GetValue(permissionAttr!)!;
        permissions.ShouldContain(PermissionConstants.ADMIN_SYSTEM_SETTINGS);
    }

    [Fact(DisplayName = "When a filament is created, Create returns 201 with the filament.")]
    public async Task Create_ReturnsCreated()
    {
        // Arrange
        var command = new CreateFilamentCommand
        {
            Manufacturer = "Acme",
            Type = MaterialType.Pla,
            Color = "Red",
            Diameter = "1.75"
        };
        var filament = new Filament { Manufacturer = "Acme", Type = MaterialType.Pla, Color = "Red", Diameter = "1.75" };
        var service = new Mock<ICreateFilamentService>();
        service.Setup(s => s.CreateAsync(command, It.IsAny<CancellationToken>())).ReturnsAsync(filament);
        var controller = new CreateFilamentController(service.Object);

        // Act
        var result = await controller.Create(command);

        // Assert
        result.ShouldBeOfType<CreatedAtActionResult>().Value.ShouldBe(filament);
    }
}
