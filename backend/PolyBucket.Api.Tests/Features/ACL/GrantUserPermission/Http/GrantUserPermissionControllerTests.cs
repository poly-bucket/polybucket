using System;
using System.Threading;
using System.Threading.Tasks;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;
using Moq;
using PolyBucket.Api.Features.ACL.GrantUserPermission.Domain;
using PolyBucket.Api.Features.ACL.GrantUserPermission.Http;
using PolyBucket.Api.Tests.Testing;
using Shouldly;
using Xunit;

namespace PolyBucket.Api.Tests.Features.ACL.GrantUserPermission.Http;

public class GrantUserPermissionControllerTests
{
    [Fact(DisplayName = "When the caller has no user id, GrantUserPermission returns Unauthorized.")]
    public async Task GrantUserPermission_NoUser_ReturnsUnauthorized()
    {
        // Arrange
        var service = new Mock<IGrantUserPermissionService>();
        var controller = new GrantUserPermissionController(service.Object).WithUser(null);

        // Act
        var result = await controller.GrantUserPermission(Guid.NewGuid(), Request(), CancellationToken.None);

        // Assert
        result.ShouldBeOfType<UnauthorizedResult>();
        service.VerifyNoOtherCalls();
    }

    [Fact(DisplayName = "When a non-admin grants an admin permission, GrantUserPermission returns Forbid.")]
    public async Task GrantUserPermission_Forbidden_ReturnsForbid()
    {
        // Arrange
        var userId = Guid.NewGuid();
        var service = new Mock<IGrantUserPermissionService>();
        service.Setup(s => s.GrantAsync(userId, It.IsAny<Guid>(), It.IsAny<string>(), It.IsAny<string?>(), It.IsAny<DateTime?>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync((GrantUserPermissionOutcome.Forbidden, "Only administrators can grant admin permissions"));
        var controller = new GrantUserPermissionController(service.Object).WithUser(userId);

        // Act
        var result = await controller.GrantUserPermission(Guid.NewGuid(), Request(), CancellationToken.None);

        // Assert
        var status = result.ShouldBeOfType<ObjectResult>();
        status.StatusCode.ShouldBe(StatusCodes.Status403Forbidden);
    }

    [Fact(DisplayName = "When the grant fails, GrantUserPermission returns BadRequest.")]
    public async Task GrantUserPermission_Invalid_ReturnsBadRequest()
    {
        // Arrange
        var userId = Guid.NewGuid();
        var service = new Mock<IGrantUserPermissionService>();
        service.Setup(s => s.GrantAsync(userId, It.IsAny<Guid>(), It.IsAny<string>(), It.IsAny<string?>(), It.IsAny<DateTime?>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync((GrantUserPermissionOutcome.Invalid, "Failed to grant permission"));
        var controller = new GrantUserPermissionController(service.Object).WithUser(userId);

        // Act
        var result = await controller.GrantUserPermission(Guid.NewGuid(), Request(), CancellationToken.None);

        // Assert
        var badRequest = result.ShouldBeOfType<BadRequestObjectResult>();
        badRequest.Value.ShouldBe("Failed to grant permission");
    }

    [Fact(DisplayName = "When the permission is granted, GrantUserPermission returns Ok.")]
    public async Task GrantUserPermission_Success_ReturnsOk()
    {
        // Arrange
        var userId = Guid.NewGuid();
        var service = new Mock<IGrantUserPermissionService>();
        service.Setup(s => s.GrantAsync(userId, It.IsAny<Guid>(), It.IsAny<string>(), It.IsAny<string?>(), It.IsAny<DateTime?>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync((GrantUserPermissionOutcome.Success, null));
        var controller = new GrantUserPermissionController(service.Object).WithUser(userId);

        // Act
        var result = await controller.GrantUserPermission(Guid.NewGuid(), Request(), CancellationToken.None);

        // Assert
        var ok = result.ShouldBeOfType<OkObjectResult>();
        Message(ok.Value!).ShouldBe("Permission granted successfully");
    }

    private static GrantUserPermissionRequest Request() =>
        new() { Permission = "model.view", Reason = "review" };

    private static string Message(object value)
    {
        var property = value.GetType().GetProperty("message");
        property.ShouldNotBeNull();
        return property.GetValue(value).ShouldBeOfType<string>();
    }
}
