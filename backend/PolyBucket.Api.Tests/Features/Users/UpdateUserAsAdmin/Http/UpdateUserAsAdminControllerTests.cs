using System;
using System.Collections.Generic;
using System.Security.Claims;
using System.Threading;
using System.Threading.Tasks;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;
using Moq;
using PolyBucket.Api.Features.Users.Domain;
using PolyBucket.Api.Features.Users.UpdateUserAsAdmin.Domain;
using PolyBucket.Api.Features.Users.UpdateUserAsAdmin.Http;
using Xunit;

namespace PolyBucket.Api.Tests.Features.Users.UpdateUserAsAdmin.Http;

public class UpdateUserAsAdminControllerTests
{
    private static UpdateUserAsAdminController CreateController(
        IUpdateUserAsAdminFacade facade,
        string? actorId = null)
    {
        var controller = new UpdateUserAsAdminController(facade);
        var claims = new List<Claim>();
        if (actorId != null)
        {
            claims.Add(new Claim(ClaimTypes.NameIdentifier, actorId));
        }

        controller.ControllerContext = new ControllerContext
        {
            HttpContext = new DefaultHttpContext
            {
                User = new ClaimsPrincipal(new ClaimsIdentity(claims, "test"))
            }
        };
        return controller;
    }

    private static UpdateUserAsAdminRequest Request()
    {
        var roleId = Guid.NewGuid();
        return new UpdateUserAsAdminRequest
        {
            Email = "maker@example.com",
            Username = "maker",
            PrimaryRoleId = roleId,
            RoleIds = new List<Guid> { roleId }
        };
    }

    [Fact(DisplayName = "When the update succeeds, UpdateUserAsAdmin returns Ok.")]
    public async Task UpdateUserAsAdmin_Success_ReturnsOk()
    {
        // Arrange
        var userId = Guid.NewGuid();
        var facade = new Mock<IUpdateUserAsAdminFacade>();
        facade.Setup(f => f.UpdateAsync(It.IsAny<UpdateUserAsAdminCommand>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync(UpdateUserAsAdminResult.Success(new AdminUserDetails
            {
                Id = userId,
                Email = "maker@example.com",
                Username = "maker"
            }));
        var controller = CreateController(facade.Object, Guid.NewGuid().ToString());

        // Act
        var result = await controller.UpdateUserAsAdmin(userId, Request(), CancellationToken.None);

        // Assert
        var ok = Assert.IsType<OkObjectResult>(result.Result);
        var body = Assert.IsType<UpdateUserAsAdminResponseDto>(ok.Value);
        Assert.Equal("maker", body.Username);
    }

    [Fact(DisplayName = "When the request is invalid, UpdateUserAsAdmin returns BadRequest.")]
    public async Task UpdateUserAsAdmin_Invalid_ReturnsBadRequest()
    {
        // Arrange
        var facade = new Mock<IUpdateUserAsAdminFacade>();
        facade.Setup(f => f.UpdateAsync(It.IsAny<UpdateUserAsAdminCommand>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync(UpdateUserAsAdminResult.Fail(UpdateUserAsAdminStatus.Invalid, "Select at least one role"));
        var controller = CreateController(facade.Object, Guid.NewGuid().ToString());

        // Act
        var result = await controller.UpdateUserAsAdmin(Guid.NewGuid(), Request(), CancellationToken.None);

        // Assert
        var badRequest = Assert.IsType<BadRequestObjectResult>(result.Result);
        Assert.Equal(400, badRequest.StatusCode);
    }

    [Fact(DisplayName = "When the caller cannot assign a role, UpdateUserAsAdmin returns Forbidden.")]
    public async Task UpdateUserAsAdmin_Forbidden_ReturnsForbidden()
    {
        // Arrange
        var facade = new Mock<IUpdateUserAsAdminFacade>();
        facade.Setup(f => f.UpdateAsync(It.IsAny<UpdateUserAsAdminCommand>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync(UpdateUserAsAdminResult.Fail(UpdateUserAsAdminStatus.Forbidden, "Insufficient privileges to assign this role"));
        var controller = CreateController(facade.Object, Guid.NewGuid().ToString());

        // Act
        var result = await controller.UpdateUserAsAdmin(Guid.NewGuid(), Request(), CancellationToken.None);

        // Assert
        var forbidden = Assert.IsType<ObjectResult>(result.Result);
        Assert.Equal(403, forbidden.StatusCode);
    }

    [Fact(DisplayName = "When the user does not exist, UpdateUserAsAdmin returns NotFound.")]
    public async Task UpdateUserAsAdmin_MissingUser_ReturnsNotFound()
    {
        // Arrange
        var facade = new Mock<IUpdateUserAsAdminFacade>();
        facade.Setup(f => f.UpdateAsync(It.IsAny<UpdateUserAsAdminCommand>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync(UpdateUserAsAdminResult.Fail(UpdateUserAsAdminStatus.NotFound, "User not found"));
        var controller = CreateController(facade.Object, Guid.NewGuid().ToString());

        // Act
        var result = await controller.UpdateUserAsAdmin(Guid.NewGuid(), Request(), CancellationToken.None);

        // Assert
        Assert.IsType<NotFoundObjectResult>(result.Result);
    }

    [Fact(DisplayName = "When the email is already used, UpdateUserAsAdmin returns Conflict.")]
    public async Task UpdateUserAsAdmin_Conflict_ReturnsConflict()
    {
        // Arrange
        var facade = new Mock<IUpdateUserAsAdminFacade>();
        facade.Setup(f => f.UpdateAsync(It.IsAny<UpdateUserAsAdminCommand>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync(UpdateUserAsAdminResult.Fail(UpdateUserAsAdminStatus.Conflict, "Email is already registered"));
        var controller = CreateController(facade.Object, Guid.NewGuid().ToString());

        // Act
        var result = await controller.UpdateUserAsAdmin(Guid.NewGuid(), Request(), CancellationToken.None);

        // Assert
        var conflict = Assert.IsType<ConflictObjectResult>(result.Result);
        Assert.Equal(409, conflict.StatusCode);
    }

    [Fact(DisplayName = "When the caller is not signed in, UpdateUserAsAdmin returns Unauthorized.")]
    public async Task UpdateUserAsAdmin_NoActor_ReturnsUnauthorized()
    {
        // Arrange
        var facade = new Mock<IUpdateUserAsAdminFacade>();
        var controller = CreateController(facade.Object);

        // Act
        var result = await controller.UpdateUserAsAdmin(Guid.NewGuid(), Request(), CancellationToken.None);

        // Assert
        Assert.IsType<UnauthorizedResult>(result.Result);
    }
}
