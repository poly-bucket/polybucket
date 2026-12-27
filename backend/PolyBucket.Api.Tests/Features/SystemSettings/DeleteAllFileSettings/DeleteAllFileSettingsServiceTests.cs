using System.Security.Claims;
using Microsoft.Extensions.Logging.Abstractions;
using Moq;
using PolyBucket.Api.Features.Authentication.Services;
using PolyBucket.Api.Features.SystemSettings.DeleteAllFileSettings.Domain;
using PolyBucket.Api.Features.SystemSettings.DeleteAllFileSettings.Repository;
using PolyBucket.Api.Features.SystemSettings.Services;
using Shouldly;

namespace PolyBucket.Api.Tests.Features.SystemSettings.DeleteAllFileSettings;

public class DeleteAllFileSettingsServiceTests
{
    private const string StoredHash = "stored-admin-hash";
    private const string ValidPassword = "ValidAdminPassword123!";

    [Fact(DisplayName = "When the caller has no user id, delete all file settings throws UnauthorizedAccessException.")]
    public async Task DeleteAllFileSettings_MissingUserId_ThrowsUnauthorized()
    {
        // Arrange
        var repository = new Mock<IDeleteAllFileSettingsRepository>();
        var sync = new Mock<IAllowedFileTypesSyncService>();
        var passwordHasher = new Mock<IPasswordHasher>();
        var service = new DeleteAllFileSettingsService(
            repository.Object,
            sync.Object,
            passwordHasher.Object,
            NullLogger<DeleteAllFileSettingsService>.Instance);
        var user = new ClaimsPrincipal(new ClaimsIdentity());

        // Act
        var act = () => service.DeleteAllFileSettingsAsync(
            new DeleteAllFileSettingsRequest { AdminPassword = ValidPassword },
            user,
            CancellationToken.None);

        // Assert
        await Should.ThrowAsync<UnauthorizedAccessException>(act);
        repository.Verify(
            item => item.DeleteAllFileSettingsAndReturnCountAsync(It.IsAny<Guid>(), It.IsAny<CancellationToken>()),
            Times.Never);
    }

    [Fact(DisplayName = "When the admin password is empty, delete all file settings throws UnauthorizedAccessException.")]
    public async Task DeleteAllFileSettings_EmptyPassword_ThrowsUnauthorized()
    {
        // Arrange
        var repository = new Mock<IDeleteAllFileSettingsRepository>();
        var sync = new Mock<IAllowedFileTypesSyncService>();
        var passwordHasher = new Mock<IPasswordHasher>();
        var service = new DeleteAllFileSettingsService(
            repository.Object,
            sync.Object,
            passwordHasher.Object,
            NullLogger<DeleteAllFileSettingsService>.Instance);
        var user = new ClaimsPrincipal(new ClaimsIdentity(
            [new Claim(ClaimTypes.NameIdentifier, Guid.NewGuid().ToString())],
            "Test"));

        // Act
        var act = () => service.DeleteAllFileSettingsAsync(
            new DeleteAllFileSettingsRequest { AdminPassword = string.Empty },
            user,
            CancellationToken.None);

        // Assert
        await Should.ThrowAsync<UnauthorizedAccessException>(act);
        repository.Verify(
            item => item.DeleteAllFileSettingsAndReturnCountAsync(It.IsAny<Guid>(), It.IsAny<CancellationToken>()),
            Times.Never);
    }

    [Fact(DisplayName = "When the admin password does not match the caller's hash, delete all file settings throws UnauthorizedAccessException.")]
    public async Task DeleteAllFileSettings_WrongPassword_ThrowsUnauthorized()
    {
        // Arrange
        var userId = Guid.NewGuid();
        var repository = new Mock<IDeleteAllFileSettingsRepository>();
        repository.Setup(r => r.GetUserPasswordHashAsync(userId, It.IsAny<CancellationToken>())).ReturnsAsync(StoredHash);
        var sync = new Mock<IAllowedFileTypesSyncService>();
        var passwordHasher = new Mock<IPasswordHasher>();
        passwordHasher.Setup(h => h.VerifyPassword("wrong-password", StoredHash)).Returns(false);
        var service = new DeleteAllFileSettingsService(
            repository.Object,
            sync.Object,
            passwordHasher.Object,
            NullLogger<DeleteAllFileSettingsService>.Instance);
        var user = new ClaimsPrincipal(new ClaimsIdentity(
            [new Claim(ClaimTypes.NameIdentifier, userId.ToString())],
            "Test"));

        // Act
        var act = () => service.DeleteAllFileSettingsAsync(
            new DeleteAllFileSettingsRequest { AdminPassword = "wrong-password" },
            user,
            CancellationToken.None);

        // Assert
        var error = await Should.ThrowAsync<UnauthorizedAccessException>(act);
        error.Message.ShouldBe("Invalid admin password");
        repository.Verify(
            item => item.DeleteAllFileSettingsAndReturnCountAsync(It.IsAny<Guid>(), It.IsAny<CancellationToken>()),
            Times.Never);
    }

    [Fact(DisplayName = "When the admin password matches the caller's hash, delete all file settings deletes rows and returns the count.")]
    public async Task DeleteAllFileSettings_ValidPassword_DeletesRows()
    {
        // Arrange
        var userId = Guid.NewGuid();
        var repository = new Mock<IDeleteAllFileSettingsRepository>();
        repository.Setup(r => r.GetUserPasswordHashAsync(userId, It.IsAny<CancellationToken>())).ReturnsAsync(StoredHash);
        repository.Setup(r => r.DeleteAllFileSettingsAndReturnCountAsync(userId, It.IsAny<CancellationToken>())).ReturnsAsync(2);
        var sync = new Mock<IAllowedFileTypesSyncService>();
        var passwordHasher = new Mock<IPasswordHasher>();
        passwordHasher.Setup(h => h.VerifyPassword(ValidPassword, StoredHash)).Returns(true);
        var service = new DeleteAllFileSettingsService(
            repository.Object,
            sync.Object,
            passwordHasher.Object,
            NullLogger<DeleteAllFileSettingsService>.Instance);
        var user = new ClaimsPrincipal(new ClaimsIdentity(
            [new Claim(ClaimTypes.NameIdentifier, userId.ToString())],
            "Test"));

        // Act
        var result = await service.DeleteAllFileSettingsAsync(
            new DeleteAllFileSettingsRequest { AdminPassword = ValidPassword },
            user,
            CancellationToken.None);

        // Assert
        result.Success.ShouldBeTrue();
        result.DeletedCount.ShouldBe(2);
        sync.Verify(s => s.SyncFromFileTypeSettingsAsync(It.IsAny<CancellationToken>()), Times.Once);
    }
}
