using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;
using Microsoft.Extensions.Logging;
using Moq;
using PolyBucket.Database.Entities.Models;
using PolyBucket.Api.Features.Authentication.Domain;
using PolyBucket.Api.Features.Authentication.RefreshToken.Domain;
using PolyBucket.Api.Features.Authentication.RefreshToken.Http;
using PolyBucket.Api.Features.Authentication.RefreshToken.Repository;
using PolyBucket.Api.Features.Authentication.Services;
using PolyBucket.Api.Features.SystemSettings.Services;
using Shouldly;
using System;
using System.Threading;
using System.Threading.Tasks;
using Xunit;
using PolyBucket.Api.Features.ACL.Domain;
using RefreshTokenModel = PolyBucket.Database.Entities.Authentication.RefreshToken;

namespace PolyBucket.Api.Tests.Features.Authentication.Http
{
    public class RefreshTokenCommandControllerTests
    {
        private readonly Mock<IRefreshTokenRepository> _authRepositoryMock;
        private readonly Mock<ITokenService> _tokenServiceMock;
        private readonly Mock<ITokenSettingsService> _tokenSettingsServiceMock;
        private readonly Mock<ILogger<RefreshTokenCommandHandler>> _loggerMock;
        private readonly RefreshTokenController _controller;
        private readonly RefreshTokenCommandHandler _handler;

        public RefreshTokenCommandControllerTests()
        {
            _authRepositoryMock = new Mock<IRefreshTokenRepository>();
            _tokenServiceMock = new Mock<ITokenService>();
            _tokenSettingsServiceMock = new Mock<ITokenSettingsService>();
            _tokenSettingsServiceMock
                .Setup(x => x.IsRefreshTokensEnabledAsync())
                .ReturnsAsync(true);
            _loggerMock = new Mock<ILogger<RefreshTokenCommandHandler>>();

            _handler = new RefreshTokenCommandHandler(
                _authRepositoryMock.Object,
                _tokenServiceMock.Object,
                _tokenSettingsServiceMock.Object,
                _loggerMock.Object);

            var httpContext = new DefaultHttpContext();
            httpContext.Connection.RemoteIpAddress = System.Net.IPAddress.Loopback;

            _controller = new RefreshTokenController(_handler, Mock.Of<ILogger<RefreshTokenController>>())
            {
                ControllerContext = new ControllerContext
                {
                    HttpContext = httpContext
                }
            };
        }

        [Fact(DisplayName = "When refresh tokens are disabled in site settings, the refresh token controller returns Unauthorized.")]
        public async Task RefreshToken_RefreshTokensDisabled_ShouldReturnUnauthorized()
        {
            // Arrange
            _tokenSettingsServiceMock
                .Setup(x => x.IsRefreshTokensEnabledAsync())
                .ReturnsAsync(false);
            var command = new RefreshTokenCommand { RefreshToken = "any-token" };

            // Act
            var result = await _controller.RefreshToken(command, CancellationToken.None);

            // Assert
            result.ShouldBeOfType<UnauthorizedObjectResult>();
            _authRepositoryMock.Verify(x => x.GetRefreshTokenAsync(It.IsAny<string>()), Times.Never);
        }

        [Fact(DisplayName = "When refreshing with a valid refresh token, the refresh token controller returns Ok with new tokens.")]
        public async Task RefreshToken_ValidToken_ShouldReturnOkWithNewTokens()
        {
            // Arrange
            var command = new RefreshTokenCommand
            {
                RefreshToken = "valid-refresh-token"
            };

            var userRole = new Role
            {
                Id = Guid.NewGuid(),
                Name = "User",
                Description = "Default user role"
            };

            var user = new User
            {
                Id = Guid.NewGuid(),
                Email = "test@example.com",
                Username = "testuser",
                RoleId = userRole.Id,
                Role = userRole,
                CreatedAt = DateTime.UtcNow,
                UpdatedAt = DateTime.UtcNow
            };

            var validRefreshToken = new RefreshTokenModel
            {
                Id = Guid.NewGuid(),
                Token = command.RefreshToken,
                UserId = user.Id,
                ExpiresAt = DateTime.UtcNow.AddDays(7),
                CreatedAt = DateTime.UtcNow.AddMinutes(-10),
                CreatedByIp = "127.0.0.1",
                RevokedAt = null,
                User = user
            };

            var newAuthResponse = new AuthenticationResponse
            {
                AccessToken = "new-access-token",
                RefreshToken = "new-refresh-token",
                AccessTokenExpiresAt = DateTime.UtcNow.AddMinutes(60),
                RefreshTokenExpiresAt = DateTime.UtcNow.AddDays(7),
                User = new UserInfo
                {
                    Id = user.Id,
                    Email = user.Email,
                    Username = user.Username,
                    Role = user.Role?.Name ?? "User"
                }
            };

            _authRepositoryMock.Setup(x => x.GetRefreshTokenAsync(command.RefreshToken))
                .ReturnsAsync(validRefreshToken);
            _authRepositoryMock.Setup(x => x.GetUserByIdAsync(user.Id, It.IsAny<CancellationToken>()))
                .ReturnsAsync(user);
            _authRepositoryMock.Setup(x => x.RevokeRefreshTokenAsync(It.IsAny<string>(), It.IsAny<string>(), It.IsAny<string>(), It.IsAny<string?>()))
                .Returns(Task.CompletedTask);
            _tokenServiceMock.Setup(x => x.GenerateAuthenticationResponse(user))
                .Returns(newAuthResponse);
            _authRepositoryMock.Setup(x => x.CreateRefreshTokenAsync(It.IsAny<RefreshTokenModel>()))
                .ReturnsAsync(It.IsAny<RefreshTokenModel>());

            // Act
            var result = await _controller.RefreshToken(command, CancellationToken.None);

            // Assert
            result.ShouldBeOfType<OkObjectResult>();
            var okResult = (OkObjectResult)result;
            var response = okResult.Value.ShouldBeOfType<RefreshTokenCommandResponse>();
            response.Authentication.ShouldNotBeNull();
            response.Authentication.AccessToken.ShouldBe("new-access-token");
            response.Authentication.RefreshToken.ShouldBe("new-refresh-token");

            // Verify all expected calls were made
            _authRepositoryMock.Verify(x => x.GetRefreshTokenAsync(command.RefreshToken), Times.Once);
            _authRepositoryMock.Verify(x => x.GetUserByIdAsync(user.Id, It.IsAny<CancellationToken>()), Times.Once);
            _authRepositoryMock.Verify(
                x => x.RevokeRefreshTokenAsync(
                    command.RefreshToken,
                    "Replaced by new token",
                    "127.0.0.1",
                    TokenHasher.Hash("new-refresh-token")),
                Times.Once);
            _tokenServiceMock.Verify(x => x.GenerateAuthenticationResponse(user), Times.Once);
            _authRepositoryMock.Verify(x => x.CreateRefreshTokenAsync(It.IsAny<RefreshTokenModel>()), Times.Once);
        }

        [Fact(DisplayName = "When refreshing with an unknown refresh token, the refresh token controller returns Unauthorized.")]
        public async Task RefreshToken_InvalidToken_ShouldReturnUnauthorized()
        {
            // Arrange
            var command = new RefreshTokenCommand
            {
                RefreshToken = "invalid-refresh-token"
            };

            _authRepositoryMock.Setup(x => x.GetRefreshTokenAsync(command.RefreshToken))
                .ReturnsAsync((RefreshTokenModel?)null);

            // Act
            var result = await _controller.RefreshToken(command, CancellationToken.None);

            // Assert
            result.ShouldBeOfType<UnauthorizedObjectResult>();
            var unauthorizedResult = (UnauthorizedObjectResult)result;
            unauthorizedResult.Value.ShouldNotBeNull();

            // Verify only token lookup was made
            _authRepositoryMock.Verify(x => x.GetRefreshTokenAsync(command.RefreshToken), Times.Once);
            _authRepositoryMock.Verify(x => x.GetUserByIdAsync(It.IsAny<Guid>(), It.IsAny<CancellationToken>()), Times.Never);
            _authRepositoryMock.Verify(x => x.RevokeRefreshTokenAsync(It.IsAny<string>(), It.IsAny<string>(), It.IsAny<string>(), It.IsAny<string?>()), Times.Never);
        }

        [Fact(DisplayName = "When refreshing with an expired refresh token, the refresh token controller returns Unauthorized.")]
        public async Task RefreshToken_ExpiredToken_ShouldReturnUnauthorized()
        {
            // Arrange
            var command = new RefreshTokenCommand
            {
                RefreshToken = "expired-refresh-token"
            };

            var userRole = new Role
            {
                Id = Guid.NewGuid(),
                Name = "User",
                Description = "Default user role"
            };

            var user = new User
            {
                Id = Guid.NewGuid(),
                Email = "test@example.com",
                Username = "testuser",
                RoleId = userRole.Id,
                Role = userRole
            };

            var expiredRefreshToken = new RefreshTokenModel
            {
                Id = Guid.NewGuid(),
                Token = command.RefreshToken,
                UserId = user.Id,
                ExpiresAt = DateTime.UtcNow.AddDays(-1), // Expired yesterday
                CreatedAt = DateTime.UtcNow.AddDays(-8),
                CreatedByIp = "127.0.0.1",
                RevokedAt = null,
                User = user
            };

            _authRepositoryMock.Setup(x => x.GetRefreshTokenAsync(command.RefreshToken))
                .ReturnsAsync(expiredRefreshToken);

            // Act
            var result = await _controller.RefreshToken(command, CancellationToken.None);

            // Assert
            result.ShouldBeOfType<UnauthorizedObjectResult>();
            var unauthorizedResult = (UnauthorizedObjectResult)result;
            unauthorizedResult.Value.ShouldNotBeNull();

            // Verify only token lookup was made
            _authRepositoryMock.Verify(x => x.GetRefreshTokenAsync(command.RefreshToken), Times.Once);
            _authRepositoryMock.Verify(x => x.GetUserByIdAsync(It.IsAny<Guid>(), It.IsAny<CancellationToken>()), Times.Never);
        }

        [Fact(DisplayName = "When refreshing with a revoked refresh token, the refresh token controller returns Unauthorized.")]
        public async Task RefreshToken_RevokedToken_ShouldReturnUnauthorized()
        {
            // Arrange
            var command = new RefreshTokenCommand
            {
                RefreshToken = "revoked-refresh-token"
            };

            var userRole = new Role
            {
                Id = Guid.NewGuid(),
                Name = "User",
                Description = "Default user role"
            };

            var user = new User
            {
                Id = Guid.NewGuid(),
                Email = "test@example.com",
                Username = "testuser",
                RoleId = userRole.Id,
                Role = userRole
            };

            var revokedRefreshToken = new RefreshTokenModel
            {
                Id = Guid.NewGuid(),
                Token = command.RefreshToken,
                UserId = user.Id,
                ExpiresAt = DateTime.UtcNow.AddDays(7),
                CreatedAt = DateTime.UtcNow.AddMinutes(-10),
                CreatedByIp = "127.0.0.1",
                RevokedAt = DateTime.UtcNow.AddMinutes(-5), // Revoked 5 minutes ago
                RevokedByIp = "127.0.0.1",
                ReasonRevoked = "Manual revocation",
                User = user
            };

            _authRepositoryMock.Setup(x => x.GetRefreshTokenAsync(command.RefreshToken))
                .ReturnsAsync(revokedRefreshToken);
            _authRepositoryMock.Setup(x => x.RevokeAllRefreshTokensForUserAsync(user.Id, It.IsAny<string>(), It.IsAny<string>()))
                .Returns(Task.CompletedTask);

            // Act
            var result = await _controller.RefreshToken(command, CancellationToken.None);

            // Assert
            result.ShouldBeOfType<UnauthorizedObjectResult>();
            var unauthorizedResult = (UnauthorizedObjectResult)result;
            unauthorizedResult.Value.ShouldNotBeNull();

            _authRepositoryMock.Verify(x => x.GetRefreshTokenAsync(command.RefreshToken), Times.Once);
            _authRepositoryMock.Verify(
                x => x.RevokeAllRefreshTokensForUserAsync(user.Id, "Refresh token reuse detected", "127.0.0.1"),
                Times.Once);
            _authRepositoryMock.Verify(x => x.GetUserByIdAsync(It.IsAny<Guid>(), It.IsAny<CancellationToken>()), Times.Never);
        }

        [Fact(DisplayName = "When refreshing a token but the associated user is not found, the refresh token controller returns Unauthorized.")]
        public async Task RefreshToken_UserNotFound_ShouldReturnUnauthorized()
        {
            // Arrange
            var command = new RefreshTokenCommand
            {
                RefreshToken = "valid-refresh-token"
            };

            var userRole = new Role
            {
                Id = Guid.NewGuid(),
                Name = "User",
                Description = "Default user role"
            };

            var user = new User
            {
                Id = Guid.NewGuid(),
                Email = "test@example.com",
                Username = "testuser",
                RoleId = userRole.Id,
                Role = userRole
            };

            var validRefreshToken = new RefreshTokenModel
            {
                Id = Guid.NewGuid(),
                Token = command.RefreshToken,
                UserId = user.Id,
                ExpiresAt = DateTime.UtcNow.AddDays(7),
                CreatedAt = DateTime.UtcNow.AddMinutes(-10),
                CreatedByIp = "127.0.0.1",
                RevokedAt = null,
                User = user
            };

            _authRepositoryMock.Setup(x => x.GetRefreshTokenAsync(command.RefreshToken))
                .ReturnsAsync(validRefreshToken);
            _authRepositoryMock.Setup(x => x.GetUserByIdAsync(user.Id, It.IsAny<CancellationToken>()))
                .ReturnsAsync((User?)null);

            // Act
            var result = await _controller.RefreshToken(command, CancellationToken.None);

            // Assert
            result.ShouldBeOfType<UnauthorizedObjectResult>();
            var unauthorizedResult = (UnauthorizedObjectResult)result;
            unauthorizedResult.Value.ShouldNotBeNull();

            // Verify token lookup and user lookup were made
            _authRepositoryMock.Verify(x => x.GetRefreshTokenAsync(command.RefreshToken), Times.Once);
            _authRepositoryMock.Verify(x => x.GetUserByIdAsync(user.Id, It.IsAny<CancellationToken>()), Times.Once);
            _authRepositoryMock.Verify(x => x.RevokeRefreshTokenAsync(It.IsAny<string>(), It.IsAny<string>(), It.IsAny<string>(), It.IsAny<string?>()), Times.Never);
        }

        [Fact(DisplayName = "When refreshing a token with an invalid model state, the refresh token controller returns BadRequest.")]
        public async Task RefreshToken_InvalidModelState_ShouldReturnBadRequest()
        {
            // Arrange
            var command = new RefreshTokenCommand
            {
                RefreshToken = "" // Invalid empty token
            };

            _controller.ModelState.AddModelError("RefreshToken", "Refresh token is required");

            // Act
            var result = await _controller.RefreshToken(command, CancellationToken.None);

            // Assert
            result.ShouldBeOfType<BadRequestObjectResult>();
            var badRequestResult = (BadRequestObjectResult)result;
            badRequestResult.Value.ShouldNotBeNull();

            // Verify no repository calls were made
            _authRepositoryMock.Verify(x => x.GetRefreshTokenAsync(It.IsAny<string>()), Times.Never);
        }

        [Fact(DisplayName = "When refreshing a token and the repository throws an exception, the refresh token controller returns InternalServerError.")]
        public async Task RefreshToken_RepositoryThrowsException_ShouldReturnInternalServerError()
        {
            // Arrange
            var command = new RefreshTokenCommand
            {
                RefreshToken = "valid-refresh-token"
            };

            _authRepositoryMock.Setup(x => x.GetRefreshTokenAsync(command.RefreshToken))
                .ThrowsAsync(new Exception("Database connection failed"));

            // Act
            var result = await _controller.RefreshToken(command, CancellationToken.None);

            // Assert
            result.ShouldBeOfType<ObjectResult>();
            var errorResult = (ObjectResult)result;
            errorResult.StatusCode.ShouldBe(500);
            errorResult.Value.ShouldNotBeNull();

            // Verify only the first repository call was made
            _authRepositoryMock.Verify(x => x.GetRefreshTokenAsync(command.RefreshToken), Times.Once);
            _authRepositoryMock.Verify(x => x.GetUserByIdAsync(It.IsAny<Guid>(), It.IsAny<CancellationToken>()), Times.Never);
        }

        [Fact(DisplayName = "When refreshing a token and the token service throws an exception, the refresh token controller returns InternalServerError.")]
        public async Task RefreshToken_TokenServiceThrowsException_ShouldReturnInternalServerError()
        {
            // Arrange
            var command = new RefreshTokenCommand
            {
                RefreshToken = "valid-refresh-token"
            };

            var userRole = new Role
            {
                Id = Guid.NewGuid(),
                Name = "User",
                Description = "Default user role"
            };

            var user = new User
            {
                Id = Guid.NewGuid(),
                Email = "test@example.com",
                Username = "testuser",
                RoleId = userRole.Id,
                Role = userRole
            };

            var validRefreshToken = new RefreshTokenModel
            {
                Id = Guid.NewGuid(),
                Token = command.RefreshToken,
                UserId = user.Id,
                ExpiresAt = DateTime.UtcNow.AddDays(7),
                CreatedAt = DateTime.UtcNow.AddMinutes(-10),
                CreatedByIp = "127.0.0.1",
                RevokedAt = null,
                User = user
            };

            _authRepositoryMock.Setup(x => x.GetRefreshTokenAsync(command.RefreshToken))
                .ReturnsAsync(validRefreshToken);
            _authRepositoryMock.Setup(x => x.GetUserByIdAsync(user.Id, It.IsAny<CancellationToken>()))
                .ReturnsAsync(user);
            _authRepositoryMock.Setup(x => x.RevokeRefreshTokenAsync(It.IsAny<string>(), It.IsAny<string>(), It.IsAny<string>(), It.IsAny<string?>()))
                .Returns(Task.CompletedTask);
            _tokenServiceMock.Setup(x => x.GenerateAuthenticationResponse(user))
                .Throws(new Exception("Token generation failed"));

            // Act
            var result = await _controller.RefreshToken(command, CancellationToken.None);

            // Assert
            result.ShouldBeOfType<ObjectResult>();
            var errorResult = (ObjectResult)result;
            errorResult.StatusCode.ShouldBe(500);
            errorResult.Value.ShouldNotBeNull();

            // Verify all expected calls were made up to the point of failure
            _authRepositoryMock.Verify(x => x.GetRefreshTokenAsync(command.RefreshToken), Times.Once);
            _authRepositoryMock.Verify(x => x.GetUserByIdAsync(user.Id, It.IsAny<CancellationToken>()), Times.Once);
            _authRepositoryMock.Verify(
                x => x.RevokeRefreshTokenAsync(
                    command.RefreshToken,
                    "Replaced by new token",
                    "127.0.0.1",
                    TokenHasher.Hash("new-refresh-token")),
                Times.Once);
            _tokenServiceMock.Verify(x => x.GenerateAuthenticationResponse(user), Times.Once);
            _authRepositoryMock.Verify(x => x.CreateRefreshTokenAsync(It.IsAny<RefreshTokenModel>()), Times.Never);
        }
    }
} 