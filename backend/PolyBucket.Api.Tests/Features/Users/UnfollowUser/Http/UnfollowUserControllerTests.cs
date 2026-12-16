using System.Text.Json;
using Microsoft.AspNetCore.Mvc;
using Moq;
using PolyBucket.Api.Features.Users.UnfollowUser.Domain;
using PolyBucket.Api.Features.Users.UnfollowUser.Http;
using PolyBucket.Api.Tests.Testing;
using Shouldly;
using Xunit;

namespace PolyBucket.Api.Tests.Features.Users.UnfollowUser.Http;

public class UnfollowUserControllerTests
{
    [Fact(DisplayName = "When the unfollow request has no user claim, the controller returns Unauthorized.")]
    public async Task UnfollowUser_NoUser_ReturnsUnauthorized()
    {
        // Arrange
        var service = new Mock<IUnfollowUserService>();
        var controller = new UnfollowUserController(service.Object).WithUser(null);

        // Act
        var result = await controller.UnfollowUser(Guid.NewGuid(), CancellationToken.None);

        // Assert
        result.ShouldBeOfType<UnauthorizedResult>();
        service.Verify(s => s.UnfollowAsync(It.IsAny<Guid>(), It.IsAny<Guid>(), It.IsAny<CancellationToken>()), Times.Never);
    }

    [Fact(DisplayName = "When unfollow runs, the controller returns 200.")]
    public async Task UnfollowUser_Success_ReturnsOk()
    {
        // Arrange
        var followerId = Guid.NewGuid();
        var targetId = Guid.NewGuid();
        var service = new Mock<IUnfollowUserService>();
        var controller = new UnfollowUserController(service.Object).WithUser(followerId);

        // Act
        var result = await controller.UnfollowUser(targetId, CancellationToken.None);

        // Assert
        var ok = result.ShouldBeOfType<OkObjectResult>();
        Message(ok.Value).ShouldBe("Unfollowed user");
        service.Verify(s => s.UnfollowAsync(followerId, targetId, It.IsAny<CancellationToken>()), Times.Once);
    }

    private static string Message(object? value)
    {
        var json = JsonSerializer.Serialize(value);
        using var document = JsonDocument.Parse(json);
        return document.RootElement.GetProperty("message").GetString()!;
    }
}
