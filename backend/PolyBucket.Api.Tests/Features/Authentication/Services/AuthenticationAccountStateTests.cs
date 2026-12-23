using System;
using PolyBucket.Api.Features.Authentication.Services;
using PolyBucket.Database.Entities.Models;
using Shouldly;
using Xunit;

namespace PolyBucket.Api.Tests.Features.Authentication.Services;

public class AuthenticationAccountStateTests
{
    [Fact(DisplayName = "When the user is active, CanAuthenticate returns true.")]
    public void CanAuthenticate_ActiveUser_ReturnsTrue()
    {
        // Arrange
        var user = new User { Id = Guid.NewGuid(), CanLogin = true, IsBanned = false };

        // Act
        var result = AuthenticationAccountState.CanAuthenticate(user);

        // Assert
        result.ShouldBeTrue();
    }

    [Fact(DisplayName = "When the user is banned without expiry, CanAuthenticate returns false.")]
    public void CanAuthenticate_PermanentBan_ReturnsFalse()
    {
        // Arrange
        var user = new User { Id = Guid.NewGuid(), CanLogin = true, IsBanned = true, BanExpiresAt = null };

        // Act
        var result = AuthenticationAccountState.CanAuthenticate(user);

        // Assert
        result.ShouldBeFalse();
    }

    [Fact(DisplayName = "When the ban has expired, CanAuthenticate returns true.")]
    public void CanAuthenticate_ExpiredBan_ReturnsTrue()
    {
        // Arrange
        var user = new User
        {
            Id = Guid.NewGuid(),
            CanLogin = true,
            IsBanned = true,
            BanExpiresAt = DateTime.UtcNow.AddMinutes(-5)
        };

        // Act
        var result = AuthenticationAccountState.CanAuthenticate(user);

        // Assert
        result.ShouldBeTrue();
    }

    [Fact(DisplayName = "When CanLogin is false, EnsureCanAuthenticate throws invalid credentials.")]
    public void EnsureCanAuthenticate_CannotLogin_Throws()
    {
        // Arrange
        var user = new User { Id = Guid.NewGuid(), CanLogin = false };

        // Act
        var act = () => AuthenticationAccountState.EnsureCanAuthenticate(user);

        // Assert
        var error = act.ShouldThrow<UnauthorizedAccessException>();
        error.Message.ShouldBe(AuthenticationAccountState.InvalidCredentialsMessage);
    }
}