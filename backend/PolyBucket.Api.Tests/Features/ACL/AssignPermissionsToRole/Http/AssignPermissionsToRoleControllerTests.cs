using System;
using System.Collections.Generic;
using System.Threading;
using System.Threading.Tasks;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;
using Moq;
using PolyBucket.Api.Features.ACL.AssignPermissionsToRole.Domain;
using PolyBucket.Api.Features.ACL.AssignPermissionsToRole.Http;
using PolyBucket.Api.Tests.Testing;
using Shouldly;
using Xunit;

namespace PolyBucket.Api.Tests.Features.ACL.AssignPermissionsToRole.Http;

public class AssignPermissionsToRoleControllerTests
{
    [Fact(DisplayName = "When the caller has no user id, AssignPermissionsToRole returns Unauthorized.")]
    public async Task AssignPermissionsToRole_NoUser_ReturnsUnauthorized()
    {
        // Arrange
        var service = new Mock<IAssignPermissionsToRoleService>();
        var controller = new AssignPermissionsToRoleController(service.Object).WithUser(null);

        // Act
        var result = await controller.AssignPermissionsToRole(Guid.NewGuid(), Request(), CancellationToken.None);

        // Assert
        result.ShouldBeOfType<UnauthorizedResult>();
        service.VerifyNoOtherCalls();
    }

    [Fact(DisplayName = "When the caller cannot manage the role, AssignPermissionsToRole returns Forbid.")]
    public async Task AssignPermissionsToRole_Forbidden_ReturnsForbid()
    {
        // Arrange
        var userId = Guid.NewGuid();
        var service = new Mock<IAssignPermissionsToRoleService>();
        service.Setup(s => s.AssignAsync(userId, It.IsAny<Guid>(), It.IsAny<IReadOnlyList<string>>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync((AssignPermissionsToRoleOutcome.Forbidden, "Insufficient privileges to manage this role"));
        var controller = new AssignPermissionsToRoleController(service.Object).WithUser(userId);

        // Act
        var result = await controller.AssignPermissionsToRole(Guid.NewGuid(), Request(), CancellationToken.None);

        // Assert
        var status = result.ShouldBeOfType<ObjectResult>();
        status.StatusCode.ShouldBe(StatusCodes.Status403Forbidden);
    }

    [Fact(DisplayName = "When permission assignment fails, AssignPermissionsToRole returns BadRequest.")]
    public async Task AssignPermissionsToRole_Invalid_ReturnsBadRequest()
    {
        // Arrange
        var userId = Guid.NewGuid();
        var service = new Mock<IAssignPermissionsToRoleService>();
        service.Setup(s => s.AssignAsync(userId, It.IsAny<Guid>(), It.IsAny<IReadOnlyList<string>>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync((AssignPermissionsToRoleOutcome.Invalid, "Failed to assign permissions: boom"));
        var controller = new AssignPermissionsToRoleController(service.Object).WithUser(userId);

        // Act
        var result = await controller.AssignPermissionsToRole(Guid.NewGuid(), Request(), CancellationToken.None);

        // Assert
        var badRequest = result.ShouldBeOfType<BadRequestObjectResult>();
        badRequest.Value.ShouldBe("Failed to assign permissions: boom");
    }

    [Fact(DisplayName = "When permissions are assigned, AssignPermissionsToRole returns Ok.")]
    public async Task AssignPermissionsToRole_Success_ReturnsOk()
    {
        // Arrange
        var userId = Guid.NewGuid();
        var service = new Mock<IAssignPermissionsToRoleService>();
        service.Setup(s => s.AssignAsync(userId, It.IsAny<Guid>(), It.IsAny<IReadOnlyList<string>>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync((AssignPermissionsToRoleOutcome.Success, null));
        var controller = new AssignPermissionsToRoleController(service.Object).WithUser(userId);

        // Act
        var result = await controller.AssignPermissionsToRole(Guid.NewGuid(), Request(), CancellationToken.None);

        // Assert
        var ok = result.ShouldBeOfType<OkObjectResult>();
        Message(ok.Value!).ShouldBe("Permissions assigned successfully");
    }

    private static AssignPermissionsToRoleRequest Request() =>
        new() { PermissionNames = new List<string> { "model.view" } };

    private static string Message(object value)
    {
        var property = value.GetType().GetProperty("message");
        property.ShouldNotBeNull();
        return property.GetValue(value).ShouldBeOfType<string>();
    }
}
