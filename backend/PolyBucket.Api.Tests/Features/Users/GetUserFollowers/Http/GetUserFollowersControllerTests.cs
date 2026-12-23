using System.Text.Json;
using Microsoft.AspNetCore.Mvc;
using Microsoft.Extensions.Logging;
using Moq;
using PolyBucket.Api.Features.ACL.Domain;
using PolyBucket.Api.Features.ACL.Services;
using PolyBucket.Api.Features.Users.GetUserFollowers.Domain;
using PolyBucket.Api.Features.Users.GetUserFollowers.Http;
using PolyBucket.Api.Tests.Testing;
using Shouldly;
using Xunit;

namespace PolyBucket.Api.Tests.Features.Users.GetUserFollowers.Http;

public class GetUserFollowersControllerTests
{
    [Fact(DisplayName = "When the page is less than 1, the followers controller returns 400 and does not call the service.")]
    public async Task GetFollowers_PageLessThanOne_ReturnsBadRequest()
    {
        // Arrange
        var service = new Mock<IGetUserFollowersService>();
        var controller = Controller(service);

        // Act
        var result = await controller.GetFollowersByUserId(Guid.NewGuid(), page: 0, pageSize: 20, CancellationToken.None);

        // Assert
        result.Result.ShouldBeOfType<BadRequestObjectResult>().Value.ShouldBe("Page number must be greater than 0");
        service.Verify(s => s.GetFollowersAsync(It.IsAny<GetUserFollowListQuery>(), It.IsAny<CancellationToken>()), Times.Never);
    }

    [Theory(DisplayName = "When the page size is outside 1 to 100, the followers controller returns 400.")]
    [InlineData(0)]
    [InlineData(101)]
    public async Task GetFollowers_InvalidPageSize_ReturnsBadRequest(int pageSize)
    {
        // Arrange
        var service = new Mock<IGetUserFollowersService>();
        var controller = Controller(service);

        // Act
        var result = await controller.GetFollowersByUserId(Guid.NewGuid(), page: 1, pageSize, CancellationToken.None);

        // Assert
        result.Result.ShouldBeOfType<BadRequestObjectResult>().Value.ShouldBe("Page size must be between 1 and 100");
        service.Verify(s => s.GetFollowersAsync(It.IsAny<GetUserFollowListQuery>(), It.IsAny<CancellationToken>()), Times.Never);
    }

    [Theory(DisplayName = "When the followers outcome is missing or private, the controller returns 404 User not found.")]
    [InlineData(GetUserFollowListOutcome.UserNotFound)]
    [InlineData(GetUserFollowListOutcome.ProfilePrivate)]
    public async Task GetFollowers_HiddenUser_ReturnsNotFound(GetUserFollowListOutcome outcome)
    {
        // Arrange
        var service = new Mock<IGetUserFollowersService>();
        service
            .Setup(s => s.GetFollowersAsync(It.IsAny<GetUserFollowListQuery>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync((outcome, null));
        var controller = Controller(service);

        // Act
        var result = await controller.GetFollowersByUserId(Guid.NewGuid(), cancellationToken: CancellationToken.None);

        // Assert
        var notFound = result.Result.ShouldBeOfType<NotFoundObjectResult>();
        Message(notFound.Value).ShouldBe("User not found");
    }

    [Fact(DisplayName = "When followers succeed, the controller returns 200 and the page.")]
    public async Task GetFollowers_Success_ReturnsOk()
    {
        // Arrange
        var page = new GetUserFollowListResult { TotalCount = 1, Page = 1, PageSize = 20, TotalPages = 1 };
        var service = new Mock<IGetUserFollowersService>();
        service
            .Setup(s => s.GetFollowersAsync(It.IsAny<GetUserFollowListQuery>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync((GetUserFollowListOutcome.Success, page));
        var controller = Controller(service);

        // Act
        var result = await controller.GetFollowersByUserId(Guid.NewGuid(), cancellationToken: CancellationToken.None);

        // Assert
        result.Result.ShouldBeOfType<OkObjectResult>().Value.ShouldBeSameAs(page);
    }

    [Fact(DisplayName = "When the caller is anonymous, the followers query has no requester id.")]
    public async Task GetFollowers_Anonymous_LeavesRequesterEmpty()
    {
        // Arrange
        GetUserFollowListQuery? captured = null;
        var service = new Mock<IGetUserFollowersService>();
        service
            .Setup(s => s.GetFollowersAsync(It.IsAny<GetUserFollowListQuery>(), It.IsAny<CancellationToken>()))
            .Callback<GetUserFollowListQuery, CancellationToken>((query, _) => captured = query)
            .ReturnsAsync((GetUserFollowListOutcome.Success, new GetUserFollowListResult()));
        var controller = Controller(service).WithUser(null);
        var targetId = Guid.NewGuid();

        // Act
        await controller.GetFollowersByUserId(targetId, cancellationToken: CancellationToken.None);

        // Assert
        captured.ShouldNotBeNull();
        captured!.UserId.ShouldBe(targetId);
        captured.RequestingUserId.ShouldBeNull();
        captured.IsRequestingUserAdmin.ShouldBeFalse();
    }

    [Fact(DisplayName = "When the owner requests followers, the query carries the owner id.")]
    public async Task GetFollowers_Owner_SetsRequesterId()
    {
        // Arrange
        var ownerId = Guid.NewGuid();
        GetUserFollowListQuery? captured = null;
        var service = new Mock<IGetUserFollowersService>();
        service
            .Setup(s => s.GetFollowersAsync(It.IsAny<GetUserFollowListQuery>(), It.IsAny<CancellationToken>()))
            .Callback<GetUserFollowListQuery, CancellationToken>((query, _) => captured = query)
            .ReturnsAsync((GetUserFollowListOutcome.Success, new GetUserFollowListResult()));
        var controller = Controller(service).WithUser(ownerId);

        // Act
        await controller.GetFollowersByUsername("owner", cancellationToken: CancellationToken.None);

        // Assert
        captured.ShouldNotBeNull();
        captured!.Username.ShouldBe("owner");
        captured.RequestingUserId.ShouldBe(ownerId);
        captured.IsRequestingUserAdmin.ShouldBeFalse();
    }

    [Fact(DisplayName = "When an admin requests followers, the query marks the caller as admin.")]
    public async Task GetFollowers_Admin_SetsAdminFlag()
    {
        // Arrange
        var adminId = Guid.NewGuid();
        GetUserFollowListQuery? captured = null;
        var service = new Mock<IGetUserFollowersService>();
        service
            .Setup(s => s.GetFollowersAsync(It.IsAny<GetUserFollowListQuery>(), It.IsAny<CancellationToken>()))
            .Callback<GetUserFollowListQuery, CancellationToken>((query, _) => captured = query)
            .ReturnsAsync((GetUserFollowListOutcome.Success, new GetUserFollowListResult()));
        var permissions = new Mock<IPermissionService>();
        permissions.Setup(p => p.HasPermissionAsync(adminId, PermissionConstants.ADMIN_VIEW_USER_DETAILS)).ReturnsAsync(true);
        var controller = new GetUserFollowersController(service.Object, permissions.Object, Mock.Of<ILogger<GetUserFollowersController>>())
            .WithUser(adminId);

        // Act
        await controller.GetFollowersByUserId(Guid.NewGuid(), cancellationToken: CancellationToken.None);

        // Assert
        captured.ShouldNotBeNull();
        captured!.RequestingUserId.ShouldBe(adminId);
        captured.IsRequestingUserAdmin.ShouldBeTrue();
    }

    private static GetUserFollowersController Controller(Mock<IGetUserFollowersService> service) =>
        new(service.Object, Mock.Of<IPermissionService>(), Mock.Of<ILogger<GetUserFollowersController>>());

    private static string Message(object? value)
    {
        var json = JsonSerializer.Serialize(value);
        using var document = JsonDocument.Parse(json);
        return document.RootElement.GetProperty("message").GetString()!;
    }
}
