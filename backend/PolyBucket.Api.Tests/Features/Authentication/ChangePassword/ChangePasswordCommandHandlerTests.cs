using System;
using System.Threading;
using System.Threading.Tasks;
using Microsoft.AspNetCore.Http;
using Microsoft.Extensions.Logging.Abstractions;
using Moq;
using PolyBucket.Api.Features.Authentication.ChangePassword.Domain;
using PolyBucket.Api.Features.Authentication.ChangePassword.Repository;
using PolyBucket.Api.Features.Authentication.Services;
using PolyBucket.Database.Entities.ACL;
using PolyBucket.Database.Entities.Authentication;
using PolyBucket.Database.Entities.Models;
using PolyBucket.Email;
using Shouldly;
using System.Security.Claims;
using Xunit;

namespace PolyBucket.Api.Tests.Features.Authentication.ChangePassword;

public class ChangePasswordCommandHandlerTests
{
    private readonly Mock<IChangePasswordRepository> _repository = new();
    private readonly Mock<IPasswordHasher> _hasher = new();
    private readonly Mock<IAccountEmailService> _email = new();
    private readonly Mock<IRecoveryCodePresentationService> _recoveryCodes = new();
    private readonly Mock<IPasswordPolicyService> _passwordPolicy = new();

    private ChangePasswordCommandHandler CreateHandler(HttpContext? httpContext = null)
    {
        var accessor = new Mock<IHttpContextAccessor>();
        accessor.Setup(a => a.HttpContext).Returns(httpContext);
        return new ChangePasswordCommandHandler(
            _repository.Object,
            _hasher.Object,
            _email.Object,
            _recoveryCodes.Object,
            _passwordPolicy.Object,
            NullLogger<ChangePasswordCommandHandler>.Instance,
            accessor.Object);
    }

    [Fact(DisplayName = "When the new password fails policy validation, change password returns failure without persisting.")]
    public async Task Handle_NewPasswordFailsPolicy_ReturnsFailure()
    {
        // Arrange
        var userId = Guid.NewGuid();
        var httpContext = new DefaultHttpContext();
        httpContext.User = new ClaimsPrincipal(new ClaimsIdentity(
            [new Claim(ClaimTypes.NameIdentifier, userId.ToString())]));

        var user = new User
        {
            Id = userId,
            PasswordHash = "hash",
            Role = new Role { Name = "User" }
        };

        _repository.Setup(r => r.GetUserForPasswordChangeAsync(userId, It.IsAny<CancellationToken>())).ReturnsAsync(user);
        _hasher.Setup(h => h.VerifyPassword("OldPass1!", user.PasswordHash)).Returns(true);
        _passwordPolicy
            .Setup(p => p.ValidateAsync("short", It.IsAny<CancellationToken>()))
            .ReturnsAsync((false, "Password must be at least 8 characters long."));
        var handler = CreateHandler(httpContext);

        // Act
        var response = await handler.Handle(new ChangePasswordCommand
        {
            CurrentPassword = "OldPass1!",
            NewPassword = "short",
            ConfirmPassword = "short"
        }, CancellationToken.None);

        // Assert
        response.Success.ShouldBeFalse();
        response.Message.ShouldContain("8");
        _repository.Verify(r => r.SaveChangesAsync(It.IsAny<CancellationToken>()), Times.Never);
    }

    [Fact(DisplayName = "When the caller has no user id, change password returns failure.")]
    public async Task Handle_NoUser_ReturnsUnauthenticated()
    {
        // Act
        var response = await CreateHandler().Handle(ValidCommand(), CancellationToken.None);

        // Assert
        response.Success.ShouldBeFalse();
        response.Message.ShouldBe("User not authenticated");
        _repository.Verify(r => r.GetUserForPasswordChangeAsync(It.IsAny<Guid>(), It.IsAny<CancellationToken>()), Times.Never);
    }

    [Fact(DisplayName = "When the user id claim is not a guid, change password returns failure.")]
    public async Task Handle_InvalidUserId_ReturnsUnauthenticated()
    {
        // Arrange
        var httpContext = new DefaultHttpContext();
        httpContext.User = new ClaimsPrincipal(new ClaimsIdentity([new Claim(ClaimTypes.NameIdentifier, "not-a-guid")]));

        // Act
        var response = await CreateHandler(httpContext).Handle(ValidCommand(), CancellationToken.None);

        // Assert
        response.Success.ShouldBeFalse();
        response.Message.ShouldBe("User not authenticated");
    }

    [Fact(DisplayName = "When the user does not exist, change password returns failure.")]
    public async Task Handle_UnknownUser_ReturnsNotFoundMessage()
    {
        // Arrange
        var userId = Guid.NewGuid();
        _repository.Setup(r => r.GetUserForPasswordChangeAsync(userId, It.IsAny<CancellationToken>())).ReturnsAsync((User?)null);

        // Act
        var response = await CreateHandler(ContextFor(userId)).Handle(ValidCommand(), CancellationToken.None);

        // Assert
        response.Success.ShouldBeFalse();
        response.Message.ShouldBe("User not found");
    }

    [Fact(DisplayName = "When the current password is wrong, change password leaves the hash unchanged.")]
    public async Task Handle_WrongPassword_ReturnsFailure()
    {
        // Arrange
        var user = UserFor(Guid.NewGuid());
        _repository.Setup(r => r.GetUserForPasswordChangeAsync(user.Id, It.IsAny<CancellationToken>())).ReturnsAsync(user);
        _hasher.Setup(h => h.VerifyPassword("OldPass1!", user.PasswordHash)).Returns(false);

        // Act
        var response = await CreateHandler(ContextFor(user.Id)).Handle(ValidCommand(), CancellationToken.None);

        // Assert
        response.Success.ShouldBeFalse();
        response.Message.ShouldBe("Current password is incorrect");
        user.PasswordHash.ShouldBe("hash");
        _repository.Verify(r => r.SaveChangesAsync(It.IsAny<CancellationToken>()), Times.Never);
    }

    [Fact(DisplayName = "When the password change succeeds, active refresh tokens are revoked and the new hash is stored.")]
    public async Task Handle_Success_RevokesRefreshTokens()
    {
        // Arrange
        var user = UserFor(Guid.NewGuid());
        var token = new RefreshToken { Id = Guid.NewGuid(), Token = "refresh", UserId = user.Id, ExpiresAt = DateTime.UtcNow.AddDays(1) };
        _repository.Setup(r => r.GetUserForPasswordChangeAsync(user.Id, It.IsAny<CancellationToken>())).ReturnsAsync(user);
        _repository.Setup(r => r.GetActiveRefreshTokensAsync(user.Id, It.IsAny<CancellationToken>())).ReturnsAsync(new List<RefreshToken> { token });
        _hasher.Setup(h => h.VerifyPassword("OldPass1!", "hash")).Returns(true);
        _hasher.Setup(h => h.GenerateSalt()).Returns("new-salt");
        _hasher.Setup(h => h.HashPassword("NewPass1!", "new-salt")).Returns("new-hash");
        _passwordPolicy.Setup(p => p.ValidateAsync("NewPass1!", It.IsAny<CancellationToken>())).ReturnsAsync((true, string.Empty));
        _recoveryCodes.Setup(r => r.TryGetPendingRecoveryCodes(user)).Returns(new List<string> { "CODE-1" });

        // Act
        var response = await CreateHandler(ContextFor(user.Id)).Handle(ValidCommand(), CancellationToken.None);

        // Assert
        response.Success.ShouldBeTrue();
        response.Message.ShouldBe("Password changed successfully");
        response.RecoveryCodes.ShouldBe(new[] { "CODE-1" });
        user.PasswordHash.ShouldBe("new-hash");
        user.Salt.ShouldBe("new-salt");
        user.RequiresPasswordChange.ShouldBeFalse();
        token.RevokedAt.ShouldNotBeNull();
        token.ReasonRevoked.ShouldBe("Password changed");
        token.RevokedByIp.ShouldBe("203.0.113.8");
        _repository.Verify(r => r.MarkAdminConfiguredAsync(It.IsAny<Guid>(), It.IsAny<CancellationToken>()), Times.Never);
        _email.Verify(e => e.SendPasswordChangedAsync(user, It.Is<ClientRequestInfo>(c => c.IpAddress == "203.0.113.8"), It.IsAny<bool>(), It.IsAny<CancellationToken>()), Times.Once);
    }

    [Fact(DisplayName = "When an administrator has not finished first-time setup, change password marks the administrator configured.")]
    public async Task Handle_AdminFirstTimeSetup_MarksConfigured()
    {
        // Arrange
        var user = UserFor(Guid.NewGuid());
        user.Role = new Role { Name = "Admin" };
        user.HasCompletedFirstTimeSetup = false;
        _repository.Setup(r => r.GetUserForPasswordChangeAsync(user.Id, It.IsAny<CancellationToken>())).ReturnsAsync(user);
        _repository.Setup(r => r.GetActiveRefreshTokensAsync(user.Id, It.IsAny<CancellationToken>())).ReturnsAsync(new List<RefreshToken>());
        _hasher.Setup(h => h.VerifyPassword("OldPass1!", "hash")).Returns(true);
        _hasher.Setup(h => h.GenerateSalt()).Returns("salt");
        _hasher.Setup(h => h.HashPassword(It.IsAny<string>(), It.IsAny<string>())).Returns("hashed");
        _passwordPolicy.Setup(p => p.ValidateAsync(It.IsAny<string>(), It.IsAny<CancellationToken>())).ReturnsAsync((true, string.Empty));

        // Act
        var response = await CreateHandler(ContextFor(user.Id)).Handle(ValidCommand(), CancellationToken.None);

        // Assert
        response.Success.ShouldBeTrue();
        response.RequiresFirstTimeSetup.ShouldBeTrue();
        _repository.Verify(r => r.MarkAdminConfiguredAsync(user.Id, It.IsAny<CancellationToken>()), Times.Once);
    }

    [Fact(DisplayName = "When saving the password change throws, change password returns the generic failure message.")]
    public async Task Handle_SaveThrows_ReturnsGenericFailure()
    {
        // Arrange
        var user = UserFor(Guid.NewGuid());
        _repository.Setup(r => r.GetUserForPasswordChangeAsync(user.Id, It.IsAny<CancellationToken>())).ReturnsAsync(user);
        _repository.Setup(r => r.GetActiveRefreshTokensAsync(user.Id, It.IsAny<CancellationToken>())).ReturnsAsync(new List<RefreshToken>());
        _repository.Setup(r => r.SaveChangesAsync(It.IsAny<CancellationToken>())).ThrowsAsync(new InvalidOperationException("db"));
        _hasher.Setup(h => h.VerifyPassword("OldPass1!", "hash")).Returns(true);
        _hasher.Setup(h => h.GenerateSalt()).Returns("salt");
        _hasher.Setup(h => h.HashPassword(It.IsAny<string>(), It.IsAny<string>())).Returns("hashed");
        _passwordPolicy.Setup(p => p.ValidateAsync(It.IsAny<string>(), It.IsAny<CancellationToken>())).ReturnsAsync((true, string.Empty));

        // Act
        var response = await CreateHandler(ContextFor(user.Id)).Handle(ValidCommand(), CancellationToken.None);

        // Assert
        response.Success.ShouldBeFalse();
        response.Message.ShouldBe("Failed to change password. Please try again.");
    }

    private static ChangePasswordCommand ValidCommand() => new()
    {
        CurrentPassword = "OldPass1!",
        NewPassword = "NewPass1!",
        ConfirmPassword = "NewPass1!",
        Client = new ClientRequestInfo("203.0.113.8", "test")
    };

    private static HttpContext ContextFor(Guid userId)
    {
        var httpContext = new DefaultHttpContext();
        httpContext.User = new ClaimsPrincipal(new ClaimsIdentity([new Claim(ClaimTypes.NameIdentifier, userId.ToString())]));
        return httpContext;
    }

    private static User UserFor(Guid userId) => new()
    {
        Id = userId,
        PasswordHash = "hash",
        Salt = "old-salt",
        RequiresPasswordChange = true,
        Role = new Role { Name = "User" }
    };
}