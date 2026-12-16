using System.Security.Claims;
using Microsoft.Extensions.Logging.Abstractions;
using Moq;
using PolyBucket.Api.Features.SystemSettings.DeleteAllFileSettings.Domain;
using PolyBucket.Api.Features.SystemSettings.DeleteAllFileSettings.Repository;
using PolyBucket.Api.Features.SystemSettings.Services;
using Shouldly;

namespace PolyBucket.Api.Tests.Features.SystemSettings.DeleteAllFileSettings;

public class DeleteAllFileSettingsServiceTests
{
    [Fact(DisplayName = "When the caller has no user id, delete all file settings throws UnauthorizedAccessException.")]
    public async Task DeleteAllFileSettings_MissingUserId_ThrowsUnauthorized()
    {
        // Arrange
        var repository = new Mock<IDeleteAllFileSettingsRepository>();
        var sync = new Mock<IAllowedFileTypesSyncService>();
        var service = new DeleteAllFileSettingsService(
            repository.Object,
            sync.Object,
            NullLogger<DeleteAllFileSettingsService>.Instance);
        var user = new ClaimsPrincipal(new ClaimsIdentity());

        // Act
        var act = () => service.DeleteAllFileSettingsAsync(
            new DeleteAllFileSettingsRequest { AdminPassword = "secret" },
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
        var service = new DeleteAllFileSettingsService(
            repository.Object,
            sync.Object,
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
}
