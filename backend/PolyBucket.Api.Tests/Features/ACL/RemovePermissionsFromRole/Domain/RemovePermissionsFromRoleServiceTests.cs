using System;
using System.Collections.Generic;
using System.Threading;
using System.Threading.Tasks;
using Moq;
using PolyBucket.Api.Features.ACL.RemovePermissionsFromRole.Domain;
using PolyBucket.Api.Features.ACL.Services;
using Shouldly;
using Xunit;

namespace PolyBucket.Api.Tests.Features.ACL.RemovePermissionsFromRole.Domain;

public class RemovePermissionsFromRoleServiceTests
{
    [Fact(DisplayName = "When the actor id is empty, RemovePermissions returns Unauthorized.")]
    public async Task Remove_EmptyActor_ReturnsUnauthorized()
    {
        // Arrange
        var roles = new Mock<IRoleManagementService>();
        var service = new RemovePermissionsFromRoleService(roles.Object);

        // Act
        var (outcome, error) = await service.RemoveAsync(Guid.Empty, Guid.NewGuid(), new List<string> { "model.view.public" }, CancellationToken.None);

        // Assert
        outcome.ShouldBe(RemovePermissionsFromRoleOutcome.Unauthorized);
        error.ShouldBeNull();
        roles.VerifyNoOtherCalls();
    }

    [Fact(DisplayName = "When the actor cannot manage the role, RemovePermissions returns Forbidden.")]
    public async Task Remove_CannotManage_ReturnsForbidden()
    {
        // Arrange
        var actorId = Guid.NewGuid();
        var roleId = Guid.NewGuid();
        var roles = new Mock<IRoleManagementService>();
        roles.Setup(r => r.CanManageRoleAsync(actorId, roleId)).ReturnsAsync(false);
        var service = new RemovePermissionsFromRoleService(roles.Object);

        // Act
        var (outcome, error) = await service.RemoveAsync(actorId, roleId, new List<string> { "model.view.public" }, CancellationToken.None);

        // Assert
        outcome.ShouldBe(RemovePermissionsFromRoleOutcome.Forbidden);
        error.ShouldBe("Insufficient privileges to manage this role");
    }
}
