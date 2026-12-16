using System;
using System.Threading;
using System.Threading.Tasks;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;
using Moq;
using PolyBucket.Api.Features.ACL.AssignUserRole.Domain;
using PolyBucket.Api.Features.ACL.AssignUserRole.Http;
using PolyBucket.Api.Tests.Testing;
using Shouldly;
using Xunit;

namespace PolyBucket.Api.Tests.Features.ACL.AssignUserRole.Http;

public class AssignUserRoleControllerTests
{
    [Fact(DisplayName = "When the assigner cannot manage the role, AssignUserRole returns Forbid.")]
    public async Task AssignUserRole_CannotManageRole_ReturnsForbid()
    {
        // Arrange
        var userId = Guid.NewGuid();
        var service = new Mock<IAssignUserRoleService>();
        service.Setup(s => s.AssignUserRoleAsync(userId, It.IsAny<Guid>(), It.IsAny<Guid>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync((AssignUserRoleOutcome.Forbidden, "Insufficient privileges to assign this role"));
        var controller = new AssignUserRoleController(service.Object).WithUser(userId);

        // Act
        var result = await controller.AssignUserRole(Guid.NewGuid(), new AssignUserRoleRequest { RoleId = Guid.NewGuid() }, CancellationToken.None);

        // Assert
        var status = result.ShouldBeOfType<ObjectResult>();
        status.StatusCode.ShouldBe(StatusCodes.Status403Forbidden);
    }

    [Fact(DisplayName = "When the caller has no user id, AssignUserRole returns Unauthorized.")]
    public async Task AssignUserRole_NoUser_ReturnsUnauthorized()
    {
        // Arrange
        var service = new Mock<IAssignUserRoleService>();
        var controller = new AssignUserRoleController(service.Object).WithUser(null);

        // Act
        var result = await controller.AssignUserRole(Guid.NewGuid(), new AssignUserRoleRequest { RoleId = Guid.NewGuid() }, CancellationToken.None);

        // Assert
        result.ShouldBeOfType<UnauthorizedResult>();
        service.VerifyNoOtherCalls();
    }

    [Fact(DisplayName = "When role assignment fails, AssignUserRole returns BadRequest.")]
    public async Task AssignUserRole_Invalid_ReturnsBadRequest()
    {
        // Arrange
        var userId = Guid.NewGuid();
        var service = new Mock<IAssignUserRoleService>();
        service.Setup(s => s.AssignUserRoleAsync(userId, It.IsAny<Guid>(), It.IsAny<Guid>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync((AssignUserRoleOutcome.Invalid, "Failed to assign role"));
        var controller = new AssignUserRoleController(service.Object).WithUser(userId);

        // Act
        var result = await controller.AssignUserRole(Guid.NewGuid(), new AssignUserRoleRequest { RoleId = Guid.NewGuid() }, CancellationToken.None);

        // Assert
        var badRequest = result.ShouldBeOfType<BadRequestObjectResult>();
        badRequest.Value.ShouldBe("Failed to assign role");
    }

    [Fact(DisplayName = "When role assignment succeeds, AssignUserRole returns Ok.")]
    public async Task AssignUserRole_Success_ReturnsOk()
    {
        // Arrange
        var userId = Guid.NewGuid();
        var service = new Mock<IAssignUserRoleService>();
        service.Setup(s => s.AssignUserRoleAsync(userId, It.IsAny<Guid>(), It.IsAny<Guid>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync((AssignUserRoleOutcome.Success, null));
        var controller = new AssignUserRoleController(service.Object).WithUser(userId);

        // Act
        var result = await controller.AssignUserRole(Guid.NewGuid(), new AssignUserRoleRequest { RoleId = Guid.NewGuid() }, CancellationToken.None);

        // Assert
        var ok = result.ShouldBeOfType<OkObjectResult>();
        Message(ok.Value!).ShouldBe("Role assigned successfully");
    }

    private static string Message(object value)
    {
        var property = value.GetType().GetProperty("message");
        property.ShouldNotBeNull();
        return property.GetValue(value).ShouldBeOfType<string>();
    }
}
