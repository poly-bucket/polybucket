using System;
using System.Collections.Generic;
using System.Threading;
using System.Threading.Tasks;
using Microsoft.AspNetCore.Mvc;
using Moq;
using PolyBucket.Api.Features.ACL.GetUserPermissions.Domain;
using PolyBucket.Api.Features.ACL.GetUserPermissions.Http;
using Shouldly;
using Xunit;

namespace PolyBucket.Api.Tests.Features.ACL.GetUserPermissions.Http;

public class GetUserPermissionsControllerTests
{
    [Fact(DisplayName = "When the user has a role, GetUserPermissions returns Ok.")]
    public async Task GetUserPermissions_Found_ReturnsOk()
    {
        // Arrange
        var userId = Guid.NewGuid();
        var dto = new UserPermissionsResponseDto
        {
            UserId = userId,
            Role = new UserRoleSummaryDto { Name = "User", Priority = 100 },
            EffectivePermissions = new List<string> { "model.view" }
        };
        var service = new Mock<IGetUserPermissionsService>();
        service.Setup(s => s.GetUserPermissionsAsync(userId, It.IsAny<CancellationToken>())).ReturnsAsync(dto);
        var controller = new GetUserPermissionsController(service.Object);

        // Act
        var result = await controller.GetUserPermissions(userId, CancellationToken.None);

        // Assert
        var ok = result.Result.ShouldBeOfType<OkObjectResult>();
        ok.Value.ShouldBeOfType<UserPermissionsResponseDto>().UserId.ShouldBe(userId);
    }

    [Fact(DisplayName = "When the user has no role, GetUserPermissions returns NotFound.")]
    public async Task GetUserPermissions_Missing_ReturnsNotFound()
    {
        // Arrange
        var service = new Mock<IGetUserPermissionsService>();
        service.Setup(s => s.GetUserPermissionsAsync(It.IsAny<Guid>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync((UserPermissionsResponseDto?)null);
        var controller = new GetUserPermissionsController(service.Object);

        // Act
        var result = await controller.GetUserPermissions(Guid.NewGuid(), CancellationToken.None);

        // Assert
        var notFound = result.Result.ShouldBeOfType<NotFoundObjectResult>();
        notFound.Value.ShouldBe("User not found");
    }
}
