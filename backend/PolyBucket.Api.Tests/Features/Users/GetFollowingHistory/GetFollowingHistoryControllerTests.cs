using System;
using System.Threading;
using System.Threading.Tasks;
using Microsoft.AspNetCore.Mvc;
using Moq;
using PolyBucket.Api.Features.Users.GetFollowingHistory.Domain;
using PolyBucket.Api.Features.Users.GetFollowingHistory.Http;
using PolyBucket.Api.Tests.Testing;
using Shouldly;
using Xunit;

namespace PolyBucket.Api.Tests.Features.Users.GetFollowingHistory;

public class GetFollowingHistoryControllerTests
{
    [Fact(DisplayName = "When the owner requests a valid window, the following history controller returns Ok with the result.")]
    public async Task GetFollowingHistory_Success_ReturnsOk()
    {
        // Arrange
        var userId = Guid.NewGuid();
        var expected = new GetFollowingHistoryResult { Days = 30 };
        var service = new Mock<IGetFollowingHistoryService>();
        service
            .Setup(s => s.GetHistoryAsync(It.IsAny<GetFollowingHistoryQuery>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync((GetFollowingHistoryOutcome.Success, expected));
        var controller = new GetFollowingHistoryController(service.Object).WithUser(userId);

        // Act
        var result = await controller.GetFollowingHistory(userId, 30, CancellationToken.None);

        // Assert
        result.Result.ShouldBeOfType<OkObjectResult>().Value.ShouldBeSameAs(expected);
        service.Verify(s => s.GetHistoryAsync(
            It.Is<GetFollowingHistoryQuery>(q => q.UserId == userId && q.RequestingUserId == userId && q.Days == 30),
            It.IsAny<CancellationToken>()), Times.Once);
    }

    [Fact(DisplayName = "When the request has no user claim, the following history controller returns Unauthorized.")]
    public async Task GetFollowingHistory_NoUser_ReturnsUnauthorized()
    {
        // Arrange
        var service = new Mock<IGetFollowingHistoryService>();
        var controller = new GetFollowingHistoryController(service.Object).WithUser(null);

        // Act
        var result = await controller.GetFollowingHistory(Guid.NewGuid(), 30, CancellationToken.None);

        // Assert
        result.Result.ShouldBeOfType<UnauthorizedResult>();
        service.Verify(s => s.GetHistoryAsync(It.IsAny<GetFollowingHistoryQuery>(), It.IsAny<CancellationToken>()), Times.Never);
    }

    [Fact(DisplayName = "When days is invalid, the following history controller returns BadRequest.")]
    public async Task GetFollowingHistory_InvalidDays_ReturnsBadRequest()
    {
        // Arrange
        var userId = Guid.NewGuid();
        var service = new Mock<IGetFollowingHistoryService>();
        service
            .Setup(s => s.GetHistoryAsync(It.IsAny<GetFollowingHistoryQuery>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync((GetFollowingHistoryOutcome.InvalidDays, null));
        var controller = new GetFollowingHistoryController(service.Object).WithUser(userId);

        // Act
        var result = await controller.GetFollowingHistory(userId, 14, CancellationToken.None);

        // Assert
        result.Result.ShouldBeOfType<BadRequestObjectResult>();
    }

    [Fact(DisplayName = "When the user does not exist, the following history controller returns NotFound.")]
    public async Task GetFollowingHistory_UserNotFound_ReturnsNotFound()
    {
        // Arrange
        var userId = Guid.NewGuid();
        var service = new Mock<IGetFollowingHistoryService>();
        service
            .Setup(s => s.GetHistoryAsync(It.IsAny<GetFollowingHistoryQuery>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync((GetFollowingHistoryOutcome.UserNotFound, null));
        var controller = new GetFollowingHistoryController(service.Object).WithUser(userId);

        // Act
        var result = await controller.GetFollowingHistory(userId, 30, CancellationToken.None);

        // Assert
        result.Result.ShouldBeOfType<NotFoundObjectResult>();
    }

    [Fact(DisplayName = "When the viewer is not the owner, the following history controller returns 403.")]
    public async Task GetFollowingHistory_Forbidden_Returns403()
    {
        // Arrange
        var service = new Mock<IGetFollowingHistoryService>();
        service
            .Setup(s => s.GetHistoryAsync(It.IsAny<GetFollowingHistoryQuery>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync((GetFollowingHistoryOutcome.Forbidden, null));
        var controller = new GetFollowingHistoryController(service.Object).WithUser(Guid.NewGuid());

        // Act
        var result = await controller.GetFollowingHistory(Guid.NewGuid(), 30, CancellationToken.None);

        // Assert
        result.Result.ShouldBeOfType<ObjectResult>().StatusCode.ShouldBe(403);
    }
}
