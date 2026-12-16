using System;
using System.Threading;
using System.Threading.Tasks;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;
using Moq;
using PolyBucket.Api.Features.ACL.GetAllRoles.Http;
using PolyBucket.Api.Features.ACL.UpdateRole.Domain;
using PolyBucket.Api.Features.ACL.UpdateRole.Http;
using PolyBucket.Api.Tests.Testing;
using Shouldly;
using Xunit;

namespace PolyBucket.Api.Tests.Features.ACL.UpdateRole.Http;

public class UpdateRoleControllerTests
{
    [Fact(DisplayName = "When the caller has no user id, UpdateRole returns Unauthorized.")]
    public async Task UpdateRole_NoUser_ReturnsUnauthorized()
    {
        // Arrange
        var service = new Mock<IUpdateRoleService>();
        var controller = new UpdateRoleController(service.Object).WithUser(null);

        // Act
        var result = await controller.UpdateRole(Guid.NewGuid(), new UpdateRoleRequest { Name = "Custom" }, CancellationToken.None);

        // Assert
        result.Result.ShouldBeOfType<UnauthorizedResult>();
        service.VerifyNoOtherCalls();
    }

    [Fact(DisplayName = "When the caller cannot manage the role, UpdateRole returns Forbid.")]
    public async Task UpdateRole_Forbidden_ReturnsForbid()
    {
        // Arrange
        var userId = Guid.NewGuid();
        var service = new Mock<IUpdateRoleService>();
        service.Setup(s => s.UpdateRoleAsync(userId, It.IsAny<Guid>(), It.IsAny<UpdateRoleRequest>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync((UpdateRoleOutcome.Forbidden, null, "Insufficient privileges to manage this role"));
        var controller = new UpdateRoleController(service.Object).WithUser(userId);

        // Act
        var result = await controller.UpdateRole(Guid.NewGuid(), new UpdateRoleRequest(), CancellationToken.None);

        // Assert
        var status = result.Result.ShouldBeOfType<ObjectResult>();
        status.StatusCode.ShouldBe(StatusCodes.Status403Forbidden);
    }

    [Fact(DisplayName = "When the role is missing after the privilege check, UpdateRole returns NotFound.")]
    public async Task UpdateRole_NotFound_ReturnsNotFound()
    {
        // Arrange
        var userId = Guid.NewGuid();
        var service = new Mock<IUpdateRoleService>();
        service.Setup(s => s.UpdateRoleAsync(userId, It.IsAny<Guid>(), It.IsAny<UpdateRoleRequest>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync((UpdateRoleOutcome.NotFound, null, "Role not found"));
        var controller = new UpdateRoleController(service.Object).WithUser(userId);

        // Act
        var result = await controller.UpdateRole(Guid.NewGuid(), new UpdateRoleRequest(), CancellationToken.None);

        // Assert
        var notFound = result.Result.ShouldBeOfType<NotFoundObjectResult>();
        notFound.Value.ShouldBe("Role not found");
    }

    [Fact(DisplayName = "When the role update is rejected, UpdateRole returns BadRequest.")]
    public async Task UpdateRole_Invalid_ReturnsBadRequest()
    {
        // Arrange
        var userId = Guid.NewGuid();
        var service = new Mock<IUpdateRoleService>();
        service.Setup(s => s.UpdateRoleAsync(userId, It.IsAny<Guid>(), It.IsAny<UpdateRoleRequest>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync((UpdateRoleOutcome.Invalid, null, "Role with name 'Dup' already exists"));
        var controller = new UpdateRoleController(service.Object).WithUser(userId);

        // Act
        var result = await controller.UpdateRole(Guid.NewGuid(), new UpdateRoleRequest { Name = "Dup" }, CancellationToken.None);

        // Assert
        var badRequest = result.Result.ShouldBeOfType<BadRequestObjectResult>();
        badRequest.Value.ShouldBe("Role with name 'Dup' already exists");
    }

    [Fact(DisplayName = "When the role is updated, UpdateRole returns Ok with the role DTO.")]
    public async Task UpdateRole_Success_ReturnsOk()
    {
        // Arrange
        var userId = Guid.NewGuid();
        var roleId = Guid.NewGuid();
        var dto = new RoleDto { Id = roleId, Name = "Editors", Priority = 40 };
        var service = new Mock<IUpdateRoleService>();
        service.Setup(s => s.UpdateRoleAsync(userId, roleId, It.IsAny<UpdateRoleRequest>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync((UpdateRoleOutcome.Success, dto, null));
        var controller = new UpdateRoleController(service.Object).WithUser(userId);

        // Act
        var result = await controller.UpdateRole(roleId, new UpdateRoleRequest { Name = "Editors" }, CancellationToken.None);

        // Assert
        var ok = result.Result.ShouldBeOfType<OkObjectResult>();
        ok.Value.ShouldBeOfType<RoleDto>().Id.ShouldBe(roleId);
    }
}
