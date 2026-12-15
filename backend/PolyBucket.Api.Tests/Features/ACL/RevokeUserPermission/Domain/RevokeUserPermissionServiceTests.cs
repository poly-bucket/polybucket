using System;
using System.Threading;
using System.Threading.Tasks;
using Moq;
using PolyBucket.Api.Features.ACL.Domain;
using PolyBucket.Api.Features.ACL.RevokeUserPermission.Domain;
using PolyBucket.Api.Features.ACL.Services;
using Shouldly;
using Xunit;

namespace PolyBucket.Api.Tests.Features.ACL.RevokeUserPermission.Domain;

public class RevokeUserPermissionServiceTests
{
    [Fact(DisplayName = "When the actor id is empty, RevokeUserPermission returns Unauthorized.")]
    public async Task Revoke_EmptyActor_ReturnsUnauthorized()
    {
        // Arrange
        var permissions = new Mock<IPermissionService>();
        var service = new RevokeUserPermissionService(permissions.Object);

        // Act
        var (outcome, error) = await service.RevokeAsync(Guid.Empty, Guid.NewGuid(), "model.view.public", CancellationToken.None);

        // Assert
        outcome.ShouldBe(RevokeUserPermissionOutcome.Unauthorized);
        error.ShouldBeNull();
        permissions.VerifyNoOtherCalls();
    }

    [Fact(DisplayName = "When a non-admin revokes an admin permission, RevokeUserPermission returns Forbidden.")]
    public async Task Revoke_AdminPermissionByNonAdmin_ReturnsForbidden()
    {
        // Arrange
        var actorId = Guid.NewGuid();
        var permissions = new Mock<IPermissionService>();
        permissions.Setup(p => p.IsAdminAsync(actorId)).ReturnsAsync(false);
        var service = new RevokeUserPermissionService(permissions.Object);

        // Act
        var (outcome, error) = await service.RevokeAsync(actorId, Guid.NewGuid(), PermissionConstants.ADMIN_MANAGE_ROLES, CancellationToken.None);

        // Assert
        outcome.ShouldBe(RevokeUserPermissionOutcome.Forbidden);
        error.ShouldBe("Only administrators can revoke admin permissions");
    }

    [Fact(DisplayName = "When the permission service rejects the revoke, RevokeUserPermission returns Invalid.")]
    public async Task Revoke_Rejected_ReturnsInvalid()
    {
        // Arrange
        var actorId = Guid.NewGuid();
        var targetId = Guid.NewGuid();
        var permissions = new Mock<IPermissionService>();
        permissions.Setup(p => p.IsAdminAsync(actorId)).ReturnsAsync(false);
        permissions.Setup(p => p.RevokeUserPermissionAsync(targetId, "missing.permission")).ReturnsAsync(false);
        var service = new RevokeUserPermissionService(permissions.Object);

        // Act
        var (outcome, error) = await service.RevokeAsync(actorId, targetId, "missing.permission", CancellationToken.None);

        // Assert
        outcome.ShouldBe(RevokeUserPermissionOutcome.Invalid);
        error.ShouldBe("Failed to revoke permission");
    }
}
