using System;
using System.Collections.Generic;
using System.Threading;
using System.Threading.Tasks;
using Moq;
using PolyBucket.Api.Features.ACL.GetCurrentUserPermissions.Domain;
using PolyBucket.Api.Features.ACL.Services;
using Shouldly;
using Xunit;

namespace PolyBucket.Api.Tests.Features.ACL.GetCurrentUserPermissions.Domain;

public class GetCurrentUserPermissionsServiceTests
{
    [Fact(DisplayName = "When the user has no role, GetCurrentUserPermissions returns null.")]
    public async Task GetCurrentUserPermissions_NoRole_ReturnsNull()
    {
        // Arrange
        var userId = Guid.NewGuid();
        var permissions = new Mock<IPermissionService>();
        permissions.Setup(p => p.GetUserRoleAsync(userId)).ReturnsAsync((Role?)null);
        var service = new GetCurrentUserPermissionsService(permissions.Object);

        // Act
        var dto = await service.GetCurrentUserPermissionsAsync(userId, CancellationToken.None);

        // Assert
        dto.ShouldBeNull();
    }

    [Fact(DisplayName = "When the user has a role, GetCurrentUserPermissions returns effective names and overrides.")]
    public async Task GetCurrentUserPermissions_WithRole_ReturnsOverrides()
    {
        // Arrange
        var userId = Guid.NewGuid();
        var expires = DateTime.UtcNow.AddDays(1);
        var role = new Role { Id = Guid.NewGuid(), Name = "User", Priority = 100 };
        var permissions = new Mock<IPermissionService>();
        permissions.Setup(p => p.GetUserRoleAsync(userId)).ReturnsAsync(role);
        permissions.Setup(p => p.GetUserPermissionsAsync(userId)).ReturnsAsync(new List<string> { "model.view.public" });
        permissions.Setup(p => p.GetUserPermissionOverridesAsync(userId)).ReturnsAsync(new List<UserPermission>
        {
            new()
            {
                Id = Guid.NewGuid(),
                Permission = new Permission { Name = "model.view.public" },
                IsGranted = false,
                Reason = "temp",
                ExpiresAt = expires,
                GrantedByUser = new User { Username = "ada" },
                CreatedAt = DateTime.UtcNow
            }
        });
        var service = new GetCurrentUserPermissionsService(permissions.Object);

        // Act
        var dto = await service.GetCurrentUserPermissionsAsync(userId, CancellationToken.None);

        // Assert
        dto.ShouldNotBeNull();
        dto.EffectivePermissions.ShouldContain("model.view.public");
        dto.PermissionOverrides.Count.ShouldBe(1);
        dto.PermissionOverrides[0].IsGranted.ShouldBeFalse();
        dto.PermissionOverrides[0].ExpiresAt.ShouldBe(expires);
        dto.PermissionOverrides[0].GrantedByUsername.ShouldBe("ada");
    }
}
