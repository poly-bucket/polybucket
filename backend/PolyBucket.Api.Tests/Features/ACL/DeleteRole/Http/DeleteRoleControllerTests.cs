using System;
using System.Threading;
using System.Threading.Tasks;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;
using Moq;
using PolyBucket.Api.Features.ACL.DeleteRole.Domain;
using PolyBucket.Api.Features.ACL.DeleteRole.Http;
using PolyBucket.Api.Tests.Testing;
using Shouldly;
using Xunit;

namespace PolyBucket.Api.Tests.Features.ACL.DeleteRole.Http;

public class DeleteRoleControllerTests
{
    [Fact(DisplayName = "When the caller has no user id, DeleteRole returns Unauthorized.")]
    public async Task DeleteRole_NoUser_ReturnsUnauthorized()
    {
        // Arrange
        var service = new Mock<IDeleteRoleService>();
        var controller = new DeleteRoleController(service.Object).WithUser(null);

        // Act
        var result = await controller.DeleteRole(Guid.NewGuid(), CancellationToken.None);

        // Assert
        result.ShouldBeOfType<UnauthorizedResult>();
        service.VerifyNoOtherCalls();
    }

    [Fact(DisplayName = "When the caller cannot delete the role, DeleteRole returns Forbid.")]
    public async Task DeleteRole_Forbidden_ReturnsForbid()
    {
        // Arrange
        var userId = Guid.NewGuid();
        var service = new Mock<IDeleteRoleService>();
        service.Setup(s => s.DeleteRoleAsync(userId, It.IsAny<Guid>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync((DeleteRoleOutcome.Forbidden, "Insufficient privileges to delete this role"));
        var controller = new DeleteRoleController(service.Object).WithUser(userId);

        // Act
        var result = await controller.DeleteRole(Guid.NewGuid(), CancellationToken.None);

        // Assert
        var status = result.ShouldBeOfType<ObjectResult>();
        status.StatusCode.ShouldBe(StatusCodes.Status403Forbidden);
    }

    [Fact(DisplayName = "When the role is missing after the privilege check, DeleteRole returns NotFound.")]
    public async Task DeleteRole_NotFound_ReturnsNotFound()
    {
        // Arrange
        var userId = Guid.NewGuid();
        var service = new Mock<IDeleteRoleService>();
        service.Setup(s => s.DeleteRoleAsync(userId, It.IsAny<Guid>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync((DeleteRoleOutcome.NotFound, "Role not found or cannot be deleted"));
        var controller = new DeleteRoleController(service.Object).WithUser(userId);

        // Act
        var result = await controller.DeleteRole(Guid.NewGuid(), CancellationToken.None);

        // Assert
        var notFound = result.ShouldBeOfType<NotFoundObjectResult>();
        notFound.Value.ShouldBe("Role not found or cannot be deleted");
    }

    [Fact(DisplayName = "When role deletion is rejected, DeleteRole returns BadRequest.")]
    public async Task DeleteRole_Invalid_ReturnsBadRequest()
    {
        // Arrange
        var userId = Guid.NewGuid();
        var service = new Mock<IDeleteRoleService>();
        service.Setup(s => s.DeleteRoleAsync(userId, It.IsAny<Guid>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync((DeleteRoleOutcome.Invalid, "System roles cannot be deleted"));
        var controller = new DeleteRoleController(service.Object).WithUser(userId);

        // Act
        var result = await controller.DeleteRole(Guid.NewGuid(), CancellationToken.None);

        // Assert
        var badRequest = result.ShouldBeOfType<BadRequestObjectResult>();
        badRequest.Value.ShouldBe("System roles cannot be deleted");
    }

    [Fact(DisplayName = "When the role is deleted, DeleteRole returns NoContent.")]
    public async Task DeleteRole_Success_ReturnsNoContent()
    {
        // Arrange
        var userId = Guid.NewGuid();
        var service = new Mock<IDeleteRoleService>();
        service.Setup(s => s.DeleteRoleAsync(userId, It.IsAny<Guid>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync((DeleteRoleOutcome.Success, null));
        var controller = new DeleteRoleController(service.Object).WithUser(userId);

        // Act
        var result = await controller.DeleteRole(Guid.NewGuid(), CancellationToken.None);

        // Assert
        result.ShouldBeOfType<NoContentResult>();
    }
}
