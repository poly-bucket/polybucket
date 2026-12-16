using System;
using System.Collections.Generic;
using System.Threading;
using System.Threading.Tasks;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;
using Moq;
using PolyBucket.Api.Features.ACL.RemovePermissionsFromRole.Domain;
using PolyBucket.Api.Features.ACL.RemovePermissionsFromRole.Http;
using PolyBucket.Api.Tests.Testing;
using Shouldly;
using Xunit;

namespace PolyBucket.Api.Tests.Features.ACL.RemovePermissionsFromRole.Http;

public class RemovePermissionsFromRoleControllerTests
{
    [Fact(DisplayName = "When the caller has no user id, RemovePermissionsFromRole returns Unauthorized.")]
    public async Task RemovePermissionsFromRole_NoUser_ReturnsUnauthorized()
    {
        // Arrange
        var service = new Mock<IRemovePermissionsFromRoleService>();
        var controller = new RemovePermissionsFromRoleController(service.Object).WithUser(null);

        // Act
        var result = await controller.RemovePermissionsFromRole(Guid.NewGuid(), Request(), CancellationToken.None);

        // Assert
        result.ShouldBeOfType<UnauthorizedResult>();
        service.VerifyNoOtherCalls();
    }

    [Fact(DisplayName = "When the caller cannot manage the role, RemovePermissionsFromRole returns Forbid.")]
    public async Task RemovePermissionsFromRole_Forbidden_ReturnsForbid()
    {
        // Arrange
        var userId = Guid.NewGuid();
        var service = new Mock<IRemovePermissionsFromRoleService>();
        service.Setup(s => s.RemoveAsync(userId, It.IsAny<Guid>(), It.IsAny<IReadOnlyList<string>>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync((RemovePermissionsFromRoleOutcome.Forbidden, "Insufficient privileges to manage this role"));
        var controller = new RemovePermissionsFromRoleController(service.Object).WithUser(userId);

        // Act
        var result = await controller.RemovePermissionsFromRole(Guid.NewGuid(), Request(), CancellationToken.None);

        // Assert
        var status = result.ShouldBeOfType<ObjectResult>();
        status.StatusCode.ShouldBe(StatusCodes.Status403Forbidden);
    }

    [Fact(DisplayName = "When permission removal fails, RemovePermissionsFromRole returns BadRequest.")]
    public async Task RemovePermissionsFromRole_Invalid_ReturnsBadRequest()
    {
        // Arrange
        var userId = Guid.NewGuid();
        var service = new Mock<IRemovePermissionsFromRoleService>();
        service.Setup(s => s.RemoveAsync(userId, It.IsAny<Guid>(), It.IsAny<IReadOnlyList<string>>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync((RemovePermissionsFromRoleOutcome.Invalid, "Failed to remove permissions: boom"));
        var controller = new RemovePermissionsFromRoleController(service.Object).WithUser(userId);

        // Act
        var result = await controller.RemovePermissionsFromRole(Guid.NewGuid(), Request(), CancellationToken.None);

        // Assert
        var badRequest = result.ShouldBeOfType<BadRequestObjectResult>();
        badRequest.Value.ShouldBe("Failed to remove permissions: boom");
    }

    [Fact(DisplayName = "When permissions are removed, RemovePermissionsFromRole returns Ok.")]
    public async Task RemovePermissionsFromRole_Success_ReturnsOk()
    {
        // Arrange
        var userId = Guid.NewGuid();
        var service = new Mock<IRemovePermissionsFromRoleService>();
        service.Setup(s => s.RemoveAsync(userId, It.IsAny<Guid>(), It.IsAny<IReadOnlyList<string>>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync((RemovePermissionsFromRoleOutcome.Success, null));
        var controller = new RemovePermissionsFromRoleController(service.Object).WithUser(userId);

        // Act
        var result = await controller.RemovePermissionsFromRole(Guid.NewGuid(), Request(), CancellationToken.None);

        // Assert
        var ok = result.ShouldBeOfType<OkObjectResult>();
        Message(ok.Value!).ShouldBe("Permissions removed successfully");
    }

    private static RemovePermissionsFromRoleRequest Request() =>
        new() { PermissionNames = new List<string> { "model.view" } };

    private static string Message(object value)
    {
        var property = value.GetType().GetProperty("message");
        property.ShouldNotBeNull();
        return property.GetValue(value).ShouldBeOfType<string>();
    }
}
