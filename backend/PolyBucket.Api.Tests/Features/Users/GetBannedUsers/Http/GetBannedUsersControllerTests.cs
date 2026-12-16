using System.Reflection;
using Microsoft.AspNetCore.Mvc;
using Moq;
using PolyBucket.Api.Features.Users.GetBannedUsers.Domain;
using PolyBucket.Api.Features.Users.GetBannedUsers.Http;
using Shouldly;
using Xunit;

namespace PolyBucket.Api.Tests.Features.Users.GetBannedUsers.Http;

public class GetBannedUsersControllerTests
{
    [Fact(DisplayName = "When inspecting the get banned users controller, the controller has the ApiController and Route attributes applied.")]
    public void Controller_ShouldHaveApiControllerAndRoute()
    {
        // Arrange
        var controllerType = typeof(GetBannedUsersController);

        // Act
        var apiAttr = controllerType.GetCustomAttribute<ApiControllerAttribute>();
        var routeAttr = controllerType.GetCustomAttribute<RouteAttribute>();

        // Assert
        apiAttr.ShouldNotBeNull();
        routeAttr.ShouldNotBeNull();
        routeAttr!.Template.ShouldBe("api/admin/users");
    }

    [Theory(DisplayName = "When pagination is invalid, the banned users controller returns 400.")]
    [InlineData(0, 20)]
    [InlineData(1, 0)]
    [InlineData(1, 101)]
    public async Task GetBannedUsers_InvalidPagination_ReturnsBadRequest(int page, int pageSize)
    {
        // Arrange
        var service = new Mock<IGetBannedUsersService>();
        var controller = new GetBannedUsersController(service.Object);

        // Act
        var result = await controller.GetBannedUsers(page, pageSize, CancellationToken.None);

        // Assert
        result.ShouldBeOfType<BadRequestObjectResult>().Value.ShouldBe("Invalid pagination parameters");
        service.Verify(s => s.GetBannedUsersAsync(It.IsAny<int>(), It.IsAny<int>(), It.IsAny<CancellationToken>()), Times.Never);
    }

    [Fact(DisplayName = "When pagination is valid, the banned users controller returns the service result.")]
    public async Task GetBannedUsers_Valid_ReturnsOk()
    {
        // Arrange
        var page = new BannedUsersListResponse { TotalCount = 1, Page = 1, PageSize = 20, TotalPages = 1 };
        var service = new Mock<IGetBannedUsersService>();
        service
            .Setup(s => s.GetBannedUsersAsync(1, 20, It.IsAny<CancellationToken>()))
            .ReturnsAsync(page);
        var controller = new GetBannedUsersController(service.Object);

        // Act
        var result = await controller.GetBannedUsers(1, 20, CancellationToken.None);

        // Assert
        result.ShouldBeOfType<OkObjectResult>().Value.ShouldBeSameAs(page);
    }
}
