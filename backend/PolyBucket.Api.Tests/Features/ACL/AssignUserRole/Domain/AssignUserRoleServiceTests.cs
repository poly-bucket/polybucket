using System;
using System.Collections.Generic;
using System.Threading;
using System.Threading.Tasks;
using Moq;
using PolyBucket.Api.Features.ACL.AssignUserRole.Domain;
using PolyBucket.Api.Features.ACL.Services;
using Shouldly;
using Xunit;

namespace PolyBucket.Api.Tests.Features.ACL.AssignUserRole.Domain;

public class AssignUserRoleServiceTests
{
    [Fact(DisplayName = "When the actor id is empty, AssignUserRole returns Unauthorized.")]
    public async Task AssignUserRole_EmptyActor_ReturnsUnauthorized()
    {
        // Arrange
        var permissions = new Mock<IPermissionService>();
        var service = new AssignUserRoleService(permissions.Object);

        // Act
        var (outcome, error) = await service.AssignUserRoleAsync(Guid.Empty, Guid.NewGuid(), Guid.NewGuid(), CancellationToken.None);

        // Assert
        outcome.ShouldBe(AssignUserRoleOutcome.Unauthorized);
        error.ShouldBeNull();
        permissions.VerifyNoOtherCalls();
    }

    [Fact(DisplayName = "When the actor cannot manage the role, AssignUserRole returns Forbidden.")]
    public async Task AssignUserRole_CannotManage_ReturnsForbidden()
    {
        // Arrange
        var actorId = Guid.NewGuid();
        var roleId = Guid.NewGuid();
        var permissions = new Mock<IPermissionService>();
        permissions.Setup(p => p.CanManageRoleAsync(actorId, roleId)).ReturnsAsync(false);
        var service = new AssignUserRoleService(permissions.Object);

        // Act
        var (outcome, error) = await service.AssignUserRoleAsync(actorId, Guid.NewGuid(), roleId, CancellationToken.None);

        // Assert
        outcome.ShouldBe(AssignUserRoleOutcome.Forbidden);
        error.ShouldBe("Insufficient privileges to assign this role");
    }

    [Fact(DisplayName = "When a non-admin assigns the Admin role, AssignUserRole returns Forbidden.")]
    public async Task AssignUserRole_AdminRoleByNonAdmin_ReturnsForbidden()
    {
        // Arrange
        var actorId = Guid.NewGuid();
        var roleId = Guid.NewGuid();
        var permissions = new Mock<IPermissionService>();
        permissions.Setup(p => p.CanManageRoleAsync(actorId, roleId)).ReturnsAsync(true);
        permissions.Setup(p => p.GetAllRolesAsync()).ReturnsAsync(new List<Role> { new() { Id = roleId, Name = "Admin" } });
        permissions.Setup(p => p.IsAdminAsync(actorId)).ReturnsAsync(false);
        var service = new AssignUserRoleService(permissions.Object);

        // Act
        var (outcome, error) = await service.AssignUserRoleAsync(actorId, Guid.NewGuid(), roleId, CancellationToken.None);

        // Assert
        outcome.ShouldBe(AssignUserRoleOutcome.Forbidden);
        error.ShouldBe("Only administrators can assign the admin role");
    }

    [Fact(DisplayName = "When the permission service rejects the assignment, AssignUserRole returns Invalid.")]
    public async Task AssignUserRole_AssignFails_ReturnsInvalid()
    {
        // Arrange
        var actorId = Guid.NewGuid();
        var targetId = Guid.NewGuid();
        var roleId = Guid.NewGuid();
        var permissions = new Mock<IPermissionService>();
        permissions.Setup(p => p.CanManageRoleAsync(actorId, roleId)).ReturnsAsync(true);
        permissions.Setup(p => p.GetAllRolesAsync()).ReturnsAsync(new List<Role> { new() { Id = roleId, Name = "Editor" } });
        permissions.Setup(p => p.IsAdminAsync(actorId)).ReturnsAsync(false);
        permissions.Setup(p => p.AssignRoleAsync(targetId, roleId, actorId)).ReturnsAsync(false);
        var service = new AssignUserRoleService(permissions.Object);

        // Act
        var (outcome, error) = await service.AssignUserRoleAsync(actorId, targetId, roleId, CancellationToken.None);

        // Assert
        outcome.ShouldBe(AssignUserRoleOutcome.Invalid);
        error.ShouldBe("Failed to assign role");
    }
}
