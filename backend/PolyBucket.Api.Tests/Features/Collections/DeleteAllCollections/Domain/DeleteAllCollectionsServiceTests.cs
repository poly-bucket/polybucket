using Microsoft.Extensions.Logging.Abstractions;
using Moq;
using PolyBucket.Api.Features.ACL.Domain;
using PolyBucket.Api.Features.ACL.Services;
using PolyBucket.Api.Features.Authentication.Services;
using PolyBucket.Api.Features.Collections.DeleteAllCollections.Domain;
using PolyBucket.Api.Features.Collections.DeleteAllCollections.Repository;
using Shouldly;
using Xunit;

namespace PolyBucket.Api.Tests.Features.Collections.DeleteAllCollections.Domain;

public class DeleteAllCollectionsServiceTests
{
    private const string StoredHash = "stored-admin-hash";
    private const string ValidPassword = "ValidAdminPassword123!";
    private readonly Mock<IDeleteAllCollectionsRepository> _repository = new();
    private readonly Mock<IPermissionService> _permissions = new();
    private readonly Mock<IPasswordHasher> _passwordHasher = new();
    private readonly DeleteAllCollectionsService _service;

    public DeleteAllCollectionsServiceTests()
    {
        _passwordHasher.Setup(h => h.VerifyPassword(ValidPassword, StoredHash)).Returns(true);
        _service = new DeleteAllCollectionsService(
            _repository.Object,
            _permissions.Object,
            _passwordHasher.Object,
            NullLogger<DeleteAllCollectionsService>.Instance);
    }

    [Fact(DisplayName = "When the caller has no user id, delete-all throws UnauthorizedAccessException.")]
    public async Task DeleteAll_MissingUser_Throws()
    {
        // Arrange
        var request = new DeleteAllCollectionsRequest { AdminPassword = ValidPassword };

        // Act
        var act = () => _service.DeleteAllCollectionsAsync(
            request,
            CollectionTestUsers.Principal(null),
            CancellationToken.None);

        // Assert
        await Should.ThrowAsync<UnauthorizedAccessException>(act);
        _repository.Verify(r => r.DeleteAllCollectionsAndReturnCountAsync(It.IsAny<CancellationToken>()), Times.Never);
    }

    [Theory(DisplayName = "When the password is empty or whitespace, delete-all throws UnauthorizedAccessException.")]
    [InlineData("")]
    [InlineData("   ")]
    public async Task DeleteAll_EmptyOrWhitespacePassword_Throws(string password)
    {
        // Arrange
        var request = new DeleteAllCollectionsRequest { AdminPassword = password };

        // Act
        var act = () => _service.DeleteAllCollectionsAsync(
            request,
            CollectionTestUsers.Principal(Guid.NewGuid().ToString()),
            CancellationToken.None);

        // Assert
        await Should.ThrowAsync<UnauthorizedAccessException>(act);
        _permissions.Verify(p => p.HasPermissionAsync(It.IsAny<Guid>(), It.IsAny<string>()), Times.Never);
    }

    [Fact(DisplayName = "When the caller lacks delete-any, delete-all throws UnauthorizedAccessException.")]
    public async Task DeleteAll_MissingPermission_Throws()
    {
        // Arrange
        var userId = Guid.NewGuid();
        _permissions.Setup(p => p.HasPermissionAsync(userId, PermissionConstants.COLLECTION_DELETE_ANY)).ReturnsAsync(false);

        // Act
        var act = () => _service.DeleteAllCollectionsAsync(
            new DeleteAllCollectionsRequest { AdminPassword = ValidPassword },
            CollectionTestUsers.Principal(userId.ToString()),
            CancellationToken.None);

        // Assert
        await Should.ThrowAsync<UnauthorizedAccessException>(act);
        _repository.Verify(r => r.DeleteAllCollectionsAndReturnCountAsync(It.IsAny<CancellationToken>()), Times.Never);
    }

    [Fact(DisplayName = "When the password does not match the caller's hash, delete-all throws UnauthorizedAccessException.")]
    public async Task DeleteAll_WrongPassword_Throws()
    {
        // Arrange
        var userId = Guid.NewGuid();
        Allow(userId);

        // Act
        var act = () => _service.DeleteAllCollectionsAsync(
            new DeleteAllCollectionsRequest { AdminPassword = "wrong-password" },
            CollectionTestUsers.Principal(userId.ToString()),
            CancellationToken.None);

        // Assert
        var error = await Should.ThrowAsync<UnauthorizedAccessException>(act);
        error.Message.ShouldBe("Invalid admin password");
        _repository.Verify(r => r.DeleteAllCollectionsAndReturnCountAsync(It.IsAny<CancellationToken>()), Times.Never);
    }

    [Fact(DisplayName = "When no collections exist and the password is valid, delete-all returns a zero count.")]
    public async Task DeleteAll_None_ReturnsZero()
    {
        // Arrange
        var userId = Guid.NewGuid();
        Allow(userId);
        _repository.Setup(r => r.DeleteAllCollectionsAndReturnCountAsync(It.IsAny<CancellationToken>())).ReturnsAsync(0);

        // Act
        var result = await _service.DeleteAllCollectionsAsync(
            new DeleteAllCollectionsRequest { AdminPassword = ValidPassword },
            CollectionTestUsers.Principal(userId.ToString()),
            CancellationToken.None);

        // Assert
        result.Success.ShouldBeTrue();
        result.DeletedCount.ShouldBe(0);
        result.Message.ShouldBe("No collections found to delete");
    }

    [Fact(DisplayName = "When collections exist and the password is valid, delete-all returns that count.")]
    public async Task DeleteAll_Rows_ReturnsCount()
    {
        // Arrange
        var userId = Guid.NewGuid();
        Allow(userId);
        _repository.Setup(r => r.DeleteAllCollectionsAndReturnCountAsync(It.IsAny<CancellationToken>())).ReturnsAsync(4);

        // Act
        var result = await _service.DeleteAllCollectionsAsync(
            new DeleteAllCollectionsRequest { AdminPassword = ValidPassword },
            CollectionTestUsers.Principal(userId.ToString()),
            CancellationToken.None);

        // Assert
        result.Success.ShouldBeTrue();
        result.DeletedCount.ShouldBe(4);
        result.Message.ShouldBe("Successfully deleted 4 collections");
    }

    private void Allow(Guid userId)
    {
        _permissions.Setup(p => p.HasPermissionAsync(userId, PermissionConstants.COLLECTION_DELETE_ANY)).ReturnsAsync(true);
        _repository.Setup(r => r.GetUserPasswordHashAsync(userId, It.IsAny<CancellationToken>())).ReturnsAsync(StoredHash);
    }
}
