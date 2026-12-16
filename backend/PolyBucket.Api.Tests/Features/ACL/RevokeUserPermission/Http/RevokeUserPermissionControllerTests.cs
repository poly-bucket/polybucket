using System;
using System.Threading;
using System.Threading.Tasks;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;
using Moq;
using PolyBucket.Api.Features.ACL.RevokeUserPermission.Domain;
using PolyBucket.Api.Features.ACL.RevokeUserPermission.Http;
using PolyBucket.Api.Tests.Testing;
using Shouldly;
using Xunit;

namespace PolyBucket.Api.Tests.Features.ACL.RevokeUserPermission.Http;

public class RevokeUserPermissionControllerTests
{
    [Fact(DisplayName = "When the caller has no user id, RevokeUserPermission returns Unauthorized.")]
    public async Task RevokeUserPermission_NoUser_ReturnsUnauthorized()
    {
        // Arrange
        var service = new Mock<IRevokeUserPermissionService>();
        var controller = new RevokeUserPermissionController(service.Object).WithUser(null);

        // Act
        var result = await controller.RevokeUserPermission(Guid.NewGuid(), "model.view", CancellationToken.None);

        // Assert
        result.ShouldBeOfType<UnauthorizedResult>();
        service.VerifyNoOtherCalls();
    }

    [Fact(DisplayName = "When a non-admin revokes an admin permission, RevokeUserPermission returns Forbid.")]
    public async Task RevokeUserPermission_Forbidden_ReturnsForbid()
    {
        // Arrange
        var userId = Guid.NewGuid();
        var service = new Mock<IRevokeUserPermissionService>();
        service.Setup(s => s.RevokeAsync(userId, It.IsAny<Guid>(), It.IsAny<string>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync((RevokeUserPermissionOutcome.Forbidden, "Only administrators can revoke admin permissions"));
        var controller = new RevokeUserPermissionController(service.Object).WithUser(userId);

        // Act
        var result = await controller.RevokeUserPermission(Guid.NewGuid(), "admin.manage_roles", CancellationToken.None);

        // Assert
        var status = result.ShouldBeOfType<ObjectResult>();
        status.StatusCode.ShouldBe(StatusCodes.Status403Forbidden);
    }

    [Fact(DisplayName = "When the revoke fails, RevokeUserPermission returns BadRequest.")]
    public async Task RevokeUserPermission_Invalid_ReturnsBadRequest()
    {
        // Arrange
        var userId = Guid.NewGuid();
        var service = new Mock<IRevokeUserPermissionService>();
        service.Setup(s => s.RevokeAsync(userId, It.IsAny<Guid>(), It.IsAny<string>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync((RevokeUserPermissionOutcome.Invalid, "Failed to revoke permission"));
        var controller = new RevokeUserPermissionController(service.Object).WithUser(userId);

        // Act
        var result = await controller.RevokeUserPermission(Guid.NewGuid(), "missing.permission", CancellationToken.None);

        // Assert
        var badRequest = result.ShouldBeOfType<BadRequestObjectResult>();
        badRequest.Value.ShouldBe("Failed to revoke permission");
    }

    [Fact(DisplayName = "When the permission is revoked, RevokeUserPermission returns Ok.")]
    public async Task RevokeUserPermission_Success_ReturnsOk()
    {
        // Arrange
        var userId = Guid.NewGuid();
        var service = new Mock<IRevokeUserPermissionService>();
        service.Setup(s => s.RevokeAsync(userId, It.IsAny<Guid>(), It.IsAny<string>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync((RevokeUserPermissionOutcome.Success, null));
        var controller = new RevokeUserPermissionController(service.Object).WithUser(userId);

        // Act
        var result = await controller.RevokeUserPermission(Guid.NewGuid(), "model.view", CancellationToken.None);

        // Assert
        var ok = result.ShouldBeOfType<OkObjectResult>();
        Message(ok.Value!).ShouldBe("Permission revoked successfully");
    }

    private static string Message(object value)
    {
        var property = value.GetType().GetProperty("message");
        property.ShouldNotBeNull();
        return property.GetValue(value).ShouldBeOfType<string>();
    }
}
