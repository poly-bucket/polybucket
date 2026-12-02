using System;
using System.Collections.Generic;
using System.Threading;
using System.Threading.Tasks;
using Microsoft.AspNetCore.Mvc;
using PolyBucket.Api.Features.Users.Domain;
using PolyBucket.Api.Features.Users.GetAdminUser.Domain;
using PolyBucket.Api.Features.Users.GetAdminUser.Http;
using Moq;
using Xunit;

namespace PolyBucket.Api.Tests.Features.Users.GetAdminUser.Http;

public class GetAdminUserControllerTests
{
    [Fact(DisplayName = "When the user exists, GetAdminUser returns Ok with the editable account.")]
    public async Task GetAdminUser_UserExists_ReturnsOk()
    {
        // Arrange
        var userId = Guid.NewGuid();
        var facade = new Mock<IGetAdminUserFacade>();
        facade.Setup(f => f.GetAsync(userId, It.IsAny<CancellationToken>()))
            .ReturnsAsync(new AdminUserDetails
            {
                Id = userId,
                Email = "maker@example.com",
                Username = "maker",
                RoleIds = new List<Guid> { Guid.NewGuid() }
            });
        var controller = new GetAdminUserController(facade.Object);

        // Act
        var result = await controller.GetAdminUser(userId, CancellationToken.None);

        // Assert
        var ok = Assert.IsType<OkObjectResult>(result.Result);
        var body = Assert.IsType<GetAdminUserResponseDto>(ok.Value);
        Assert.Equal("maker@example.com", body.Email);
        Assert.Equal("maker", body.Username);
    }

    [Fact(DisplayName = "When the user does not exist, GetAdminUser returns NotFound.")]
    public async Task GetAdminUser_MissingUser_ReturnsNotFound()
    {
        // Arrange
        var facade = new Mock<IGetAdminUserFacade>();
        facade.Setup(f => f.GetAsync(It.IsAny<Guid>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync((AdminUserDetails?)null);
        var controller = new GetAdminUserController(facade.Object);

        // Act
        var result = await controller.GetAdminUser(Guid.NewGuid(), CancellationToken.None);

        // Assert
        Assert.IsType<NotFoundObjectResult>(result.Result);
    }
}
