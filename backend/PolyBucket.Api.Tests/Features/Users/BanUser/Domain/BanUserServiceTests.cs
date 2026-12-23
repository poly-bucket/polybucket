using System;
using System.Threading;
using System.Threading.Tasks;
using Moq;
using PolyBucket.Database.Entities.Models;
using PolyBucket.Api.Features.Authentication.Repository;
using PolyBucket.Api.Features.Users.BanUser.Domain;
using PolyBucket.Api.Features.Users.BanUser.Repository;
using Shouldly;
using Xunit;

namespace PolyBucket.Api.Tests.Features.Users.BanUser.Domain;

public class BanUserServiceTests
{
    private readonly Mock<IBanUserRepository> _repository = new();
    private readonly Mock<IAuthenticationRepository> _authenticationRepository = new();

    [Fact(DisplayName = "When the user exists and is not banned, ban persists the ban.")]
    public async Task BanUserAsync_Valid_BansUser()
    {
        // Arrange
        var userId = Guid.NewGuid();
        var adminId = Guid.NewGuid();
        var user = new User { Id = userId, IsBanned = false };
        _repository.Setup(r => r.FindByIdForUpdateAsync(userId, It.IsAny<CancellationToken>())).ReturnsAsync(user);
        var service = new BanUserService(_repository.Object, _authenticationRepository.Object);

        // Act
        await service.BanUserAsync(userId, adminId, "spam", null, CancellationToken.None);

        // Assert
        user.IsBanned.ShouldBeTrue();
        user.BanReason.ShouldBe("spam");
        _repository.Verify(r => r.SaveChangesAsync(It.IsAny<CancellationToken>()), Times.Once);
        _authenticationRepository.Verify(
            r => r.RevokeAllRefreshTokensForUserAsync(userId, "User banned", "system"),
            Times.Once);
    }

    [Fact(DisplayName = "When the user is missing, ban throws.")]
    public async Task BanUserAsync_MissingUser_Throws()
    {
        // Arrange
        _repository.Setup(r => r.FindByIdForUpdateAsync(It.IsAny<Guid>(), It.IsAny<CancellationToken>())).ReturnsAsync((User?)null);
        var service = new BanUserService(_repository.Object, _authenticationRepository.Object);

        // Act
        var act = () => service.BanUserAsync(Guid.NewGuid(), Guid.NewGuid(), "spam", null, CancellationToken.None);

        // Assert
        var error = await act.ShouldThrowAsync<InvalidOperationException>();
        error.Message.ShouldBe("User not found");
    }

    [Fact(DisplayName = "When the user is already banned, ban throws and does not save.")]
    public async Task BanUserAsync_AlreadyBanned_Throws()
    {
        // Arrange
        var userId = Guid.NewGuid();
        var user = new User { Id = userId, IsBanned = true, BanReason = "spam" };
        _repository.Setup(r => r.FindByIdForUpdateAsync(userId, It.IsAny<CancellationToken>())).ReturnsAsync(user);
        var service = new BanUserService(_repository.Object, _authenticationRepository.Object);

        // Act
        var act = () => service.BanUserAsync(userId, Guid.NewGuid(), "again", null, CancellationToken.None);

        // Assert
        var error = await act.ShouldThrowAsync<InvalidOperationException>();
        error.Message.ShouldBe("User is already banned");
        _repository.Verify(r => r.SaveChangesAsync(It.IsAny<CancellationToken>()), Times.Never);
    }

    [Fact(DisplayName = "When the caller bans themselves, ban throws and does not save.")]
    public async Task BanUserAsync_Self_Throws()
    {
        // Arrange
        var userId = Guid.NewGuid();
        var user = new User { Id = userId, IsBanned = false };
        _repository.Setup(r => r.FindByIdForUpdateAsync(userId, It.IsAny<CancellationToken>())).ReturnsAsync(user);
        var service = new BanUserService(_repository.Object, _authenticationRepository.Object);

        // Act
        var act = () => service.BanUserAsync(userId, userId, "self", null, CancellationToken.None);

        // Assert
        var error = await act.ShouldThrowAsync<InvalidOperationException>();
        error.Message.ShouldBe("Cannot ban yourself");
        user.IsBanned.ShouldBeFalse();
        _repository.Verify(r => r.SaveChangesAsync(It.IsAny<CancellationToken>()), Times.Never);
    }
}
