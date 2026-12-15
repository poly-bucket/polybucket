using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;
using Microsoft.Extensions.Logging;
using Moq;
using PolyBucket.Database.Entities.Models;
using PolyBucket.Api.Features.Authentication.Domain;
using PolyBucket.Api.Features.Authentication.Logout.Domain;
using PolyBucket.Api.Features.Authentication.Logout.Http;
using PolyBucket.Api.Features.Authentication.Logout.Repository;
using Shouldly;
using System;
using System.Threading;
using System.Threading.Tasks;
using Xunit;

namespace PolyBucket.Api.Tests.Features.Authentication.Http;

public class LogoutCommandControllerTests
{
    private readonly Mock<ILogoutRepository> _authRepositoryMock;
    private readonly LogoutController _controller;

    public LogoutCommandControllerTests()
    {
        _authRepositoryMock = new Mock<ILogoutRepository>();
        var handler = new LogoutCommandHandler(
            _authRepositoryMock.Object,
            Mock.Of<ILogger<LogoutCommandHandler>>());

        var httpContext = new DefaultHttpContext();
        httpContext.Connection.RemoteIpAddress = System.Net.IPAddress.Loopback;

        _controller = new LogoutController(handler, Mock.Of<ILogger<LogoutController>>())
        {
            ControllerContext = new ControllerContext { HttpContext = httpContext }
        };
    }

    [Fact(DisplayName = "When logout is called with a valid refresh token, the token is revoked and NoContent is returned.")]
    public async Task Logout_ValidToken_ShouldRevokeAndReturnNoContent()
    {
        // Arrange
        var command = new LogoutCommand { RefreshToken = "valid-refresh-token" };
        var refreshToken = new RefreshToken
        {
            Id = Guid.NewGuid(),
            Token = command.RefreshToken,
            ExpiresAt = DateTime.UtcNow.AddDays(7),
            CreatedAt = DateTime.UtcNow,
            User = new User { Email = "user@example.com" }
        };

        _authRepositoryMock
            .Setup(r => r.GetRefreshTokenAsync(command.RefreshToken))
            .ReturnsAsync(refreshToken);

        _authRepositoryMock
            .Setup(r => r.RevokeRefreshTokenAsync(command.RefreshToken, "User logged out", It.IsAny<string>()))
            .Returns(Task.CompletedTask);

        // Act
        var result = await _controller.Logout(command, CancellationToken.None);

        // Assert
        result.ShouldBeOfType<NoContentResult>();
        _authRepositoryMock.Verify(
            r => r.RevokeRefreshTokenAsync(command.RefreshToken, "User logged out", It.IsAny<string>()),
            Times.Once);
    }

    [Fact(DisplayName = "When logout is called without a refresh token, BadRequest is returned.")]
    public async Task Logout_MissingToken_ShouldReturnBadRequest()
    {
        // Arrange
        var command = new LogoutCommand { RefreshToken = "" };

        // Act
        var result = await _controller.Logout(command, CancellationToken.None);

        // Assert
        result.ShouldBeOfType<BadRequestObjectResult>();
    }

    [Fact(DisplayName = "When logout is called with an unknown refresh token, NoContent is returned and no account is named.")]
    public async Task Logout_UnknownToken_ReturnsNoContent()
    {
        // Arrange
        _authRepositoryMock.Setup(item => item.GetRefreshTokenAsync("missing-token")).ReturnsAsync((RefreshToken?)null);

        // Act
        var result = await _controller.Logout(new LogoutCommand { RefreshToken = "missing-token" }, CancellationToken.None);

        // Assert
        result.ShouldBeOfType<NoContentResult>();
        _authRepositoryMock.Verify(
            item => item.RevokeRefreshTokenAsync(It.IsAny<string>(), It.IsAny<string>(), It.IsAny<string>()),
            Times.Never);
    }
}
