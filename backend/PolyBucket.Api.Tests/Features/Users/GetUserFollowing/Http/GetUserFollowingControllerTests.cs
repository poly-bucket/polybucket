using System.Text.Json;
using Microsoft.AspNetCore.Mvc;
using Microsoft.Extensions.Logging;
using Moq;
using PolyBucket.Api.Features.ACL.Domain;
using PolyBucket.Api.Features.ACL.Services;
using PolyBucket.Api.Features.Users.GetUserFollowing.Domain;
using PolyBucket.Api.Features.Users.GetUserFollowing.Http;
using PolyBucket.Api.Tests.Testing;
using Shouldly;
using Xunit;

namespace PolyBucket.Api.Tests.Features.Users.GetUserFollowing.Http;

public class GetUserFollowingControllerTests
{
    [Fact(DisplayName = "When the page is less than 1, the following controller returns 400 and does not call the service.")]
    public async Task GetFollowing_PageLessThanOne_ReturnsBadRequest()
    {
        // Arrange
        var service = new Mock<IGetUserFollowingService>();
        var controller = Controller(service);

        // Act
        var result = await controller.GetFollowingByUserId(Guid.NewGuid(), page: 0, pageSize: 20, CancellationToken.None);

        // Assert
        result.Result.ShouldBeOfType<BadRequestObjectResult>().Value.ShouldBe("Page number must be greater than 0");
        service.Verify(s => s.GetFollowingAsync(It.IsAny<GetUserFollowingQuery>(), It.IsAny<CancellationToken>()), Times.Never);
    }

    [Theory(DisplayName = "When the page size is outside 1 to 100, the following controller returns 400.")]
    [InlineData(0)]
    [InlineData(101)]
    public async Task GetFollowing_InvalidPageSize_ReturnsBadRequest(int pageSize)
    {
        // Arrange
        var service = new Mock<IGetUserFollowingService>();
        var controller = Controller(service);

        // Act
        var result = await controller.GetFollowingByUserId(Guid.NewGuid(), page: 1, pageSize, CancellationToken.None);

        // Assert
        result.Result.ShouldBeOfType<BadRequestObjectResult>().Value.ShouldBe("Page size must be between 1 and 100");
        service.Verify(s => s.GetFollowingAsync(It.IsAny<GetUserFollowingQuery>(), It.IsAny<CancellationToken>()), Times.Never);
    }

    [Theory(DisplayName = "When the following outcome is missing or private, the controller returns 404 User not found.")]
    [InlineData(GetUserFollowingOutcome.UserNotFound)]
    [InlineData(GetUserFollowingOutcome.ProfilePrivate)]
    public async Task GetFollowing_HiddenUser_ReturnsNotFound(GetUserFollowingOutcome outcome)
    {
        // Arrange
        var service = new Mock<IGetUserFollowingService>();
        service
            .Setup(s => s.GetFollowingAsync(It.IsAny<GetUserFollowingQuery>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync((outcome, null));
        var controller = Controller(service);

        // Act
        var result = await controller.GetFollowingByUserId(Guid.NewGuid(), cancellationToken: CancellationToken.None);

        // Assert
        var notFound = result.Result.ShouldBeOfType<NotFoundObjectResult>();
        Message(notFound.Value).ShouldBe("User not found");
    }

    [Fact(DisplayName = "When following succeeds, the controller returns 200 and the page.")]
    public async Task GetFollowing_Success_ReturnsOk()
    {
        // Arrange
        var page = new GetUserFollowingResult { TotalCount = 2, Page = 1, PageSize = 20, TotalPages = 1 };
        var service = new Mock<IGetUserFollowingService>();
        service
            .Setup(s => s.GetFollowingAsync(It.IsAny<GetUserFollowingQuery>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync((GetUserFollowingOutcome.Success, page));
        var controller = Controller(service);

        // Act
        var result = await controller.GetFollowingByUserId(Guid.NewGuid(), cancellationToken: CancellationToken.None);

        // Assert
        result.Result.ShouldBeOfType<OkObjectResult>().Value.ShouldBeSameAs(page);
    }

    [Fact(DisplayName = "When the caller is anonymous, the following query has no requester id.")]
    public async Task GetFollowing_Anonymous_LeavesRequesterEmpty()
    {
        // Arrange
        GetUserFollowingQuery? captured = null;
        var service = new Mock<IGetUserFollowingService>();
        service
            .Setup(s => s.GetFollowingAsync(It.IsAny<GetUserFollowingQuery>(), It.IsAny<CancellationToken>()))
            .Callback<GetUserFollowingQuery, CancellationToken>((query, _) => captured = query)
            .ReturnsAsync((GetUserFollowingOutcome.Success, new GetUserFollowingResult()));
        var controller = Controller(service).WithUser(null);
        var targetId = Guid.NewGuid();

        // Act
        await controller.GetFollowingByUserId(targetId, cancellationToken: CancellationToken.None);

        // Assert
        captured.ShouldNotBeNull();
        captured!.UserId.ShouldBe(targetId);
        captured.RequestingUserId.ShouldBeNull();
        captured.IsRequestingUserAdmin.ShouldBeFalse();
    }

    [Fact(DisplayName = "When the owner requests following, the query carries the owner id.")]
    public async Task GetFollowing_Owner_SetsRequesterId()
    {
        // Arrange
        var ownerId = Guid.NewGuid();
        GetUserFollowingQuery? captured = null;
        var service = new Mock<IGetUserFollowingService>();
        service
            .Setup(s => s.GetFollowingAsync(It.IsAny<GetUserFollowingQuery>(), It.IsAny<CancellationToken>()))
            .Callback<GetUserFollowingQuery, CancellationToken>((query, _) => captured = query)
            .ReturnsAsync((GetUserFollowingOutcome.Success, new GetUserFollowingResult()));
        var controller = Controller(service).WithUser(ownerId);

        // Act
        await controller.GetFollowingByUsername("owner", cancellationToken: CancellationToken.None);

        // Assert
        captured.ShouldNotBeNull();
        captured!.Username.ShouldBe("owner");
        captured.RequestingUserId.ShouldBe(ownerId);
        captured.IsRequestingUserAdmin.ShouldBeFalse();
    }

    [Fact(DisplayName = "When an admin requests following, the query marks the caller as admin.")]
    public async Task GetFollowing_Admin_SetsAdminFlag()
    {
        // Arrange
        var adminId = Guid.NewGuid();
        GetUserFollowingQuery? captured = null;
        var service = new Mock<IGetUserFollowingService>();
        service
            .Setup(s => s.GetFollowingAsync(It.IsAny<GetUserFollowingQuery>(), It.IsAny<CancellationToken>()))
            .Callback<GetUserFollowingQuery, CancellationToken>((query, _) => captured = query)
            .ReturnsAsync((GetUserFollowingOutcome.Success, new GetUserFollowingResult()));
        var permissions = new Mock<IPermissionService>();
        permissions
            .Setup(p => p.HasPermissionAsync(adminId, PermissionConstants.ADMIN_VIEW_USER_DETAILS))
            .ReturnsAsync(true);
        var controller = new GetUserFollowingController(
            service.Object,
            permissions.Object,
            Mock.Of<ILogger<GetUserFollowingController>>()).WithUser(adminId, "Admin");

        // Act
        await controller.GetFollowingByUserId(Guid.NewGuid(), cancellationToken: CancellationToken.None);

        // Assert
        captured.ShouldNotBeNull();
        captured!.RequestingUserId.ShouldBe(adminId);
        captured.IsRequestingUserAdmin.ShouldBeTrue();
    }

    private static GetUserFollowingController Controller(Mock<IGetUserFollowingService> service) =>
        new(service.Object, Mock.Of<IPermissionService>(), Mock.Of<ILogger<GetUserFollowingController>>());

    private static string Message(object? value)
    {
        var json = JsonSerializer.Serialize(value);
        using var document = JsonDocument.Parse(json);
        return document.RootElement.GetProperty("message").GetString()!;
    }
}
