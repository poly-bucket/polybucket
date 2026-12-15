using System;
using System.Threading;
using System.Threading.Tasks;
using Moq;
using PolyBucket.Api.Features.ACL.DeleteRole.Domain;
using PolyBucket.Api.Features.ACL.Services;
using Shouldly;
using Xunit;

namespace PolyBucket.Api.Tests.Features.ACL.DeleteRole.Domain;

public class DeleteRoleServiceTests
{
    [Fact(DisplayName = "When the actor id is empty, DeleteRole returns Unauthorized.")]
    public async Task DeleteRole_EmptyActor_ReturnsUnauthorized()
    {
        // Arrange
        var roles = new Mock<IRoleManagementService>();
        var service = new DeleteRoleService(roles.Object);

        // Act
        var (outcome, error) = await service.DeleteRoleAsync(Guid.Empty, Guid.NewGuid(), CancellationToken.None);

        // Assert
        outcome.ShouldBe(DeleteRoleOutcome.Unauthorized);
        error.ShouldBeNull();
        roles.VerifyNoOtherCalls();
    }

    [Fact(DisplayName = "When the actor cannot delete the role, DeleteRole returns Forbidden.")]
    public async Task DeleteRole_CannotDelete_ReturnsForbidden()
    {
        // Arrange
        var actorId = Guid.NewGuid();
        var roleId = Guid.NewGuid();
        var roles = new Mock<IRoleManagementService>();
        roles.Setup(r => r.CanDeleteRoleAsync(actorId, roleId)).ReturnsAsync(false);
        var service = new DeleteRoleService(roles.Object);

        // Act
        var (outcome, error) = await service.DeleteRoleAsync(actorId, roleId, CancellationToken.None);

        // Assert
        outcome.ShouldBe(DeleteRoleOutcome.Forbidden);
        error.ShouldBe("Insufficient privileges to delete this role");
    }

    [Fact(DisplayName = "When delete returns false, DeleteRole returns NotFound.")]
    public async Task DeleteRole_NotDeleted_ReturnsNotFound()
    {
        // Arrange
        var actorId = Guid.NewGuid();
        var roleId = Guid.NewGuid();
        var roles = new Mock<IRoleManagementService>();
        roles.Setup(r => r.CanDeleteRoleAsync(actorId, roleId)).ReturnsAsync(true);
        roles.Setup(r => r.DeleteRoleAsync(roleId)).ReturnsAsync(false);
        var service = new DeleteRoleService(roles.Object);

        // Act
        var (outcome, error) = await service.DeleteRoleAsync(actorId, roleId, CancellationToken.None);

        // Assert
        outcome.ShouldBe(DeleteRoleOutcome.NotFound);
        error.ShouldBe("Role not found or cannot be deleted");
    }

    [Fact(DisplayName = "When delete throws InvalidOperationException, DeleteRole returns that message.")]
    public async Task DeleteRole_InvalidOperation_ReturnsInvalid()
    {
        // Arrange
        var actorId = Guid.NewGuid();
        var roleId = Guid.NewGuid();
        var roles = new Mock<IRoleManagementService>();
        roles.Setup(r => r.CanDeleteRoleAsync(actorId, roleId)).ReturnsAsync(true);
        roles.Setup(r => r.DeleteRoleAsync(roleId)).ThrowsAsync(new InvalidOperationException("System roles cannot be deleted"));
        var service = new DeleteRoleService(roles.Object);

        // Act
        var (outcome, error) = await service.DeleteRoleAsync(actorId, roleId, CancellationToken.None);

        // Assert
        outcome.ShouldBe(DeleteRoleOutcome.Invalid);
        error.ShouldBe("System roles cannot be deleted");
    }

    [Fact(DisplayName = "When delete throws an unexpected error, DeleteRole prefixes the message.")]
    public async Task DeleteRole_Unexpected_ReturnsFailedMessage()
    {
        // Arrange
        var actorId = Guid.NewGuid();
        var roleId = Guid.NewGuid();
        var roles = new Mock<IRoleManagementService>();
        roles.Setup(r => r.CanDeleteRoleAsync(actorId, roleId)).ReturnsAsync(true);
        roles.Setup(r => r.DeleteRoleAsync(roleId)).ThrowsAsync(new Exception("disk"));
        var service = new DeleteRoleService(roles.Object);

        // Act
        var (outcome, error) = await service.DeleteRoleAsync(actorId, roleId, CancellationToken.None);

        // Assert
        outcome.ShouldBe(DeleteRoleOutcome.Invalid);
        error.ShouldNotBeNull();
        error.ShouldStartWith("Failed to delete role");
    }
}
