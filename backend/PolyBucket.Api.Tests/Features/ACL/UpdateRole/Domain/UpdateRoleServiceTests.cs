using System;
using System.Threading;
using System.Threading.Tasks;
using Moq;
using PolyBucket.Api.Features.ACL.Services;
using PolyBucket.Api.Features.ACL.UpdateRole.Domain;
using PolyBucket.Api.Features.ACL.UpdateRole.Http;
using Shouldly;
using Xunit;

namespace PolyBucket.Api.Tests.Features.ACL.UpdateRole.Domain;

public class UpdateRoleServiceTests
{
    [Fact(DisplayName = "When the actor id is empty, UpdateRole returns Unauthorized.")]
    public async Task UpdateRole_EmptyActor_ReturnsUnauthorized()
    {
        // Arrange
        var roles = new Mock<IRoleManagementService>();
        var service = new UpdateRoleService(roles.Object);

        // Act
        var (outcome, role, error) = await service.UpdateRoleAsync(Guid.Empty, Guid.NewGuid(), new UpdateRoleRequest(), CancellationToken.None);

        // Assert
        outcome.ShouldBe(UpdateRoleOutcome.Unauthorized);
        role.ShouldBeNull();
        error.ShouldBeNull();
        roles.VerifyNoOtherCalls();
    }

    [Fact(DisplayName = "When the actor cannot manage the role, UpdateRole returns Forbidden.")]
    public async Task UpdateRole_CannotManage_ReturnsForbidden()
    {
        // Arrange
        var actorId = Guid.NewGuid();
        var roleId = Guid.NewGuid();
        var roles = new Mock<IRoleManagementService>();
        roles.Setup(r => r.CanManageRoleAsync(actorId, roleId)).ReturnsAsync(false);
        var service = new UpdateRoleService(roles.Object);

        // Act
        var (outcome, role, error) = await service.UpdateRoleAsync(actorId, roleId, new UpdateRoleRequest(), CancellationToken.None);

        // Assert
        outcome.ShouldBe(UpdateRoleOutcome.Forbidden);
        role.ShouldBeNull();
        error.ShouldBe("Insufficient privileges to manage this role");
    }
}
