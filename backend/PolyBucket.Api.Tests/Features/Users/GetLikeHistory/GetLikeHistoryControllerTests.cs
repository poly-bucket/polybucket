using System;
using System.Threading;
using System.Threading.Tasks;
using Microsoft.AspNetCore.Mvc;
using Moq;
using PolyBucket.Api.Features.Users.GetLikeHistory.Domain;
using PolyBucket.Api.Features.Users.GetLikeHistory.Http;
using PolyBucket.Api.Tests.Testing;
using Shouldly;
using Xunit;

namespace PolyBucket.Api.Tests.Features.Users.GetLikeHistory;

public class GetLikeHistoryControllerTests
{
    [Fact(DisplayName = "When the owner requests a valid window, the like history controller returns Ok with the result.")]
    public async Task GetLikeHistory_Success_ReturnsOk()
    {
        // Arrange
        var userId = Guid.NewGuid();
        var expected = new GetLikeHistoryResult { Days = 7 };
        var service = new Mock<IGetLikeHistoryService>();
        service
            .Setup(s => s.GetHistoryAsync(It.IsAny<GetLikeHistoryQuery>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync((GetLikeHistoryOutcome.Success, expected));
        var controller = new GetLikeHistoryController(service.Object).WithUser(userId);

        // Act
        var result = await controller.GetLikeHistory(userId, 7, CancellationToken.None);

        // Assert
        result.Result.ShouldBeOfType<OkObjectResult>().Value.ShouldBeSameAs(expected);
        service.Verify(s => s.GetHistoryAsync(
            It.Is<GetLikeHistoryQuery>(q => q.UserId == userId && q.RequestingUserId == userId && q.Days == 7),
            It.IsAny<CancellationToken>()), Times.Once);
    }

    [Fact(DisplayName = "When the request has no user claim, the like history controller returns Unauthorized.")]
    public async Task GetLikeHistory_NoUser_ReturnsUnauthorized()
    {
        // Arrange
        var service = new Mock<IGetLikeHistoryService>();
        var controller = new GetLikeHistoryController(service.Object).WithUser(null);

        // Act
        var result = await controller.GetLikeHistory(Guid.NewGuid(), 30, CancellationToken.None);

        // Assert
        result.Result.ShouldBeOfType<UnauthorizedResult>();
        service.Verify(s => s.GetHistoryAsync(It.IsAny<GetLikeHistoryQuery>(), It.IsAny<CancellationToken>()), Times.Never);
    }

    [Fact(DisplayName = "When days is invalid, the like history controller returns BadRequest.")]
    public async Task GetLikeHistory_InvalidDays_ReturnsBadRequest()
    {
        // Arrange
        var userId = Guid.NewGuid();
        var service = new Mock<IGetLikeHistoryService>();
        service
            .Setup(s => s.GetHistoryAsync(It.IsAny<GetLikeHistoryQuery>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync((GetLikeHistoryOutcome.InvalidDays, null));
        var controller = new GetLikeHistoryController(service.Object).WithUser(userId);

        // Act
        var result = await controller.GetLikeHistory(userId, 14, CancellationToken.None);

        // Assert
        result.Result.ShouldBeOfType<BadRequestObjectResult>();
    }

    [Fact(DisplayName = "When the user does not exist, the like history controller returns NotFound.")]
    public async Task GetLikeHistory_UserNotFound_ReturnsNotFound()
    {
        // Arrange
        var userId = Guid.NewGuid();
        var service = new Mock<IGetLikeHistoryService>();
        service
            .Setup(s => s.GetHistoryAsync(It.IsAny<GetLikeHistoryQuery>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync((GetLikeHistoryOutcome.UserNotFound, null));
        var controller = new GetLikeHistoryController(service.Object).WithUser(userId);

        // Act
        var result = await controller.GetLikeHistory(userId, 30, CancellationToken.None);

        // Assert
        result.Result.ShouldBeOfType<NotFoundObjectResult>();
    }

    [Fact(DisplayName = "When the viewer is not the owner, the like history controller returns 403.")]
    public async Task GetLikeHistory_Forbidden_Returns403()
    {
        // Arrange
        var service = new Mock<IGetLikeHistoryService>();
        service
            .Setup(s => s.GetHistoryAsync(It.IsAny<GetLikeHistoryQuery>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync((GetLikeHistoryOutcome.Forbidden, null));
        var controller = new GetLikeHistoryController(service.Object).WithUser(Guid.NewGuid());

        // Act
        var result = await controller.GetLikeHistory(Guid.NewGuid(), 30, CancellationToken.None);

        // Assert
        result.Result.ShouldBeOfType<ObjectResult>().StatusCode.ShouldBe(403);
    }
}
