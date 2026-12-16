using System;
using System.Threading;
using System.Threading.Tasks;
using Moq;
using PolyBucket.Database.Entities.Models;
using PolyBucket.Api.Features.Users.UnbanUser.Domain;
using PolyBucket.Api.Features.Users.UnbanUser.Repository;
using Shouldly;
using Xunit;

namespace PolyBucket.Api.Tests.Features.Users.UnbanUser.Domain;

public class UnbanUserServiceTests
{
    private readonly Mock<IUnbanUserRepository> _repository = new();

    [Fact(DisplayName = "When the user is banned, unban clears ban fields.")]
    public async Task UnbanUserAsync_Valid_ClearsBan()
    {
        // Arrange
        var userId = Guid.NewGuid();
        var user = new User { Id = userId, IsBanned = true, BanReason = "spam" };
        _repository.Setup(r => r.FindByIdForUpdateAsync(userId, It.IsAny<CancellationToken>())).ReturnsAsync(user);
        var service = new UnbanUserService(_repository.Object);

        // Act
        await service.UnbanUserAsync(userId, CancellationToken.None);

        // Assert
        user.IsBanned.ShouldBeFalse();
        user.BanReason.ShouldBeNull();
        _repository.Verify(r => r.SaveChangesAsync(It.IsAny<CancellationToken>()), Times.Once);
    }

    [Fact(DisplayName = "When the user is not banned, unban throws.")]
    public async Task UnbanUserAsync_NotBanned_Throws()
    {
        // Arrange
        var userId = Guid.NewGuid();
        var user = new User { Id = userId, IsBanned = false };
        _repository.Setup(r => r.FindByIdForUpdateAsync(userId, It.IsAny<CancellationToken>())).ReturnsAsync(user);
        var service = new UnbanUserService(_repository.Object);

        // Act
        var act = () => service.UnbanUserAsync(userId, CancellationToken.None);

        // Assert
        var error = await act.ShouldThrowAsync<InvalidOperationException>();
        error.Message.ShouldBe("User is not banned");
    }

    [Fact(DisplayName = "When the user is missing, unban throws.")]
    public async Task UnbanUserAsync_MissingUser_Throws()
    {
        // Arrange
        _repository.Setup(r => r.FindByIdForUpdateAsync(It.IsAny<Guid>(), It.IsAny<CancellationToken>())).ReturnsAsync((User?)null);
        var service = new UnbanUserService(_repository.Object);

        // Act
        var act = () => service.UnbanUserAsync(Guid.NewGuid(), CancellationToken.None);

        // Assert
        var error = await act.ShouldThrowAsync<InvalidOperationException>();
        error.Message.ShouldBe("User not found");
    }
}
