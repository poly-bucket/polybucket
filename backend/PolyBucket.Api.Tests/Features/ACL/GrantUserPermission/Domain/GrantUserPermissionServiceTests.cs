using System;
using System.Threading;
using System.Threading.Tasks;
using Moq;
using PolyBucket.Api.Features.ACL.Domain;
using PolyBucket.Api.Features.ACL.GrantUserPermission.Domain;
using PolyBucket.Api.Features.ACL.Services;
using Shouldly;
using Xunit;

namespace PolyBucket.Api.Tests.Features.ACL.GrantUserPermission.Domain;

public class GrantUserPermissionServiceTests
{
    [Fact(DisplayName = "When the actor id is empty, GrantUserPermission returns Unauthorized.")]
    public async Task Grant_EmptyActor_ReturnsUnauthorized()
    {
        // Arrange
        var permissions = new Mock<IPermissionService>();
        var service = new GrantUserPermissionService(permissions.Object);

        // Act
        var (outcome, error) = await service.GrantAsync(Guid.Empty, Guid.NewGuid(), "model.view.public", null, null, CancellationToken.None);

        // Assert
        outcome.ShouldBe(GrantUserPermissionOutcome.Unauthorized);
        error.ShouldBeNull();
        permissions.VerifyNoOtherCalls();
    }

    [Fact(DisplayName = "When a non-admin grants an admin permission, GrantUserPermission returns Forbidden.")]
    public async Task Grant_AdminPermissionByNonAdmin_ReturnsForbidden()
    {
        // Arrange
        var actorId = Guid.NewGuid();
        var permissions = new Mock<IPermissionService>();
        permissions.Setup(p => p.IsAdminAsync(actorId)).ReturnsAsync(false);
        var service = new GrantUserPermissionService(permissions.Object);

        // Act
        var (outcome, error) = await service.GrantAsync(actorId, Guid.NewGuid(), PermissionConstants.ADMIN_MANAGE_ROLES, null, null, CancellationToken.None);

        // Assert
        outcome.ShouldBe(GrantUserPermissionOutcome.Forbidden);
        error.ShouldBe("Only administrators can grant admin permissions");
    }

    [Fact(DisplayName = "When the permission service rejects the grant, GrantUserPermission returns Invalid.")]
    public async Task Grant_Rejected_ReturnsInvalid()
    {
        // Arrange
        var actorId = Guid.NewGuid();
        var targetId = Guid.NewGuid();
        var permissions = new Mock<IPermissionService>();
        permissions.Setup(p => p.IsAdminAsync(actorId)).ReturnsAsync(false);
        permissions.Setup(p => p.GrantUserPermissionAsync(targetId, "model.view.public", actorId, null, null)).ReturnsAsync(false);
        var service = new GrantUserPermissionService(permissions.Object);

        // Act
        var (outcome, error) = await service.GrantAsync(actorId, targetId, "model.view.public", null, null, CancellationToken.None);

        // Assert
        outcome.ShouldBe(GrantUserPermissionOutcome.Invalid);
        error.ShouldBe("Failed to grant permission");
    }
}
