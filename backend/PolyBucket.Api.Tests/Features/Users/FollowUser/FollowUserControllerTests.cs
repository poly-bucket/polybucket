using System;
using System.Security.Claims;
using System.Text.Json;
using System.Threading;
using System.Threading.Tasks;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;
using Moq;
using PolyBucket.Api.Features.Users.FollowUser.Domain;
using PolyBucket.Api.Features.Users.FollowUser.Http;
using PolyBucket.Api.Tests.Testing;
using Shouldly;
using Xunit;

namespace PolyBucket.Api.Tests.Features.Users.FollowUser;

public class FollowUserControllerTests
{
    [Fact(DisplayName = "When follow succeeds, the follow user controller returns Ok.")]
    public async Task FollowUser_Success_ReturnsOk()
    {
        var followerId = Guid.NewGuid();
        var targetId = Guid.NewGuid();
        var service = new Mock<IFollowUserService>();
        service
            .Setup(s => s.FollowAsync(followerId, targetId, It.IsAny<CancellationToken>()))
            .ReturnsAsync(FollowUserOutcome.Success);

        var controller = new FollowUserController(service.Object)
        {
            ControllerContext = new ControllerContext
            {
                HttpContext = new DefaultHttpContext
                {
                    User = new ClaimsPrincipal(new ClaimsIdentity(
                        [new Claim(ClaimTypes.NameIdentifier, followerId.ToString())],
                        "test"))
                }
            }
        };

        var result = await controller.FollowUser(targetId, CancellationToken.None);

        result.ShouldBeOfType<OkObjectResult>();
    }

    [Fact(DisplayName = "When follow targets a private profile, the follow user controller returns 403.")]
    public async Task FollowUser_PrivateTarget_ReturnsForbidden()
    {
        var followerId = Guid.NewGuid();
        var targetId = Guid.NewGuid();
        var service = new Mock<IFollowUserService>();
        service
            .Setup(s => s.FollowAsync(followerId, targetId, It.IsAny<CancellationToken>()))
            .ReturnsAsync(FollowUserOutcome.TargetPrivate);

        var controller = new FollowUserController(service.Object)
        {
            ControllerContext = new ControllerContext
            {
                HttpContext = new DefaultHttpContext
                {
                    User = new ClaimsPrincipal(new ClaimsIdentity(
                        [new Claim(ClaimTypes.NameIdentifier, followerId.ToString())],
                        "test"))
                }
            }
        };

        var result = await controller.FollowUser(targetId, CancellationToken.None);

        result.ShouldBeOfType<ObjectResult>().StatusCode.ShouldBe(403);
    }

    [Fact(DisplayName = "When the follow request has no user claim, the controller returns Unauthorized.")]
    public async Task FollowUser_NoUser_ReturnsUnauthorized()
    {
        // Arrange
        var service = new Mock<IFollowUserService>();
        var controller = new FollowUserController(service.Object).WithUser(null);

        // Act
        var result = await controller.FollowUser(Guid.NewGuid(), CancellationToken.None);

        // Assert
        result.ShouldBeOfType<UnauthorizedResult>();
        service.Verify(s => s.FollowAsync(It.IsAny<Guid>(), It.IsAny<Guid>(), It.IsAny<CancellationToken>()), Times.Never);
    }

    [Fact(DisplayName = "When the caller follows themselves, the follow user controller returns 400.")]
    public async Task FollowUser_SelfFollow_ReturnsBadRequest()
    {
        // Arrange
        var result = await Follow(FollowUserOutcome.SelfFollow);

        // Assert
        var badRequest = result.ShouldBeOfType<BadRequestObjectResult>();
        Message(badRequest.Value).ShouldBe("You cannot follow yourself");
    }

    [Fact(DisplayName = "When the follow target is missing, the follow user controller returns 404.")]
    public async Task FollowUser_TargetNotFound_ReturnsNotFound()
    {
        // Arrange
        var result = await Follow(FollowUserOutcome.TargetNotFound);

        // Assert
        var notFound = result.ShouldBeOfType<NotFoundObjectResult>();
        Message(notFound.Value).ShouldBe("User not found");
    }

    [Fact(DisplayName = "When the follow target is banned, the follow user controller returns 403.")]
    public async Task FollowUser_TargetBanned_ReturnsForbidden()
    {
        // Arrange
        var result = await Follow(FollowUserOutcome.TargetBanned);

        // Assert
        var forbidden = result.ShouldBeOfType<ObjectResult>();
        forbidden.StatusCode.ShouldBe(403);
        Message(forbidden.Value).ShouldBe("This user cannot be followed");
    }

    [Fact(DisplayName = "When the caller already follows the target, the follow user controller returns 200.")]
    public async Task FollowUser_AlreadyFollowing_ReturnsOk()
    {
        // Arrange
        var result = await Follow(FollowUserOutcome.AlreadyFollowing);

        // Assert
        var ok = result.ShouldBeOfType<OkObjectResult>();
        Message(ok.Value).ShouldBe("Already following user");
    }

    private static async Task<IActionResult> Follow(FollowUserOutcome outcome)
    {
        var followerId = Guid.NewGuid();
        var targetId = Guid.NewGuid();
        var service = new Mock<IFollowUserService>();
        service
            .Setup(s => s.FollowAsync(followerId, targetId, It.IsAny<CancellationToken>()))
            .ReturnsAsync(outcome);
        var controller = new FollowUserController(service.Object).WithUser(followerId);
        return await controller.FollowUser(targetId, CancellationToken.None);
    }

    private static string Message(object? value)
    {
        var json = JsonSerializer.Serialize(value);
        using var document = JsonDocument.Parse(json);
        return document.RootElement.GetProperty("message").GetString()!;
    }
}
