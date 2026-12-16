using Microsoft.Extensions.Logging.Abstractions;
using Moq;
using PolyBucket.Api.Features.ACL.Domain;
using PolyBucket.Api.Features.ACL.Services;
using PolyBucket.Api.Features.Collections.DeleteAllCollections.Domain;
using PolyBucket.Api.Features.Collections.DeleteAllCollections.Repository;
using Shouldly;
using Xunit;

namespace PolyBucket.Api.Tests.Features.Collections.DeleteAllCollections.Domain;

public class DeleteAllCollectionsServiceTests
{
    private readonly Mock<IDeleteAllCollectionsRepository> _repository = new();
    private readonly Mock<IPermissionService> _permissions = new();
    private readonly DeleteAllCollectionsService _service;

    public DeleteAllCollectionsServiceTests()
    {
        _service = new DeleteAllCollectionsService(
            _repository.Object,
            _permissions.Object,
            NullLogger<DeleteAllCollectionsService>.Instance);
    }

    [Fact(DisplayName = "When the caller has no user id, delete-all throws UnauthorizedAccessException.")]
    public async Task DeleteAll_MissingUser_Throws()
    {
        // Act
        var act = () => _service.DeleteAllCollectionsAsync(
            new DeleteAllCollectionsRequest { AdminPassword = "secret" },
            CollectionTestUsers.Principal(null),
            CancellationToken.None);

        // Assert
        await Should.ThrowAsync<UnauthorizedAccessException>(act);
        _repository.Verify(r => r.DeleteAllCollectionsAndReturnCountAsync(It.IsAny<CancellationToken>()), Times.Never);
    }

    [Fact(DisplayName = "When the password is empty, delete-all throws UnauthorizedAccessException.")]
    public async Task DeleteAll_EmptyPassword_Throws()
    {
        // Act
        var act = () => _service.DeleteAllCollectionsAsync(
            new DeleteAllCollectionsRequest { AdminPassword = "" },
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
            new DeleteAllCollectionsRequest { AdminPassword = "not-checked" },
            CollectionTestUsers.Principal(userId.ToString()),
            CancellationToken.None);

        // Assert
        await Should.ThrowAsync<UnauthorizedAccessException>(act);
        _repository.Verify(r => r.DeleteAllCollectionsAndReturnCountAsync(It.IsAny<CancellationToken>()), Times.Never);
    }

    [Fact(DisplayName = "When no collections exist, delete-all returns a zero count.")]
    public async Task DeleteAll_None_ReturnsZero()
    {
        // Arrange
        var userId = Guid.NewGuid();
        Allow(userId);
        _repository.Setup(r => r.DeleteAllCollectionsAndReturnCountAsync(It.IsAny<CancellationToken>())).ReturnsAsync(0);

        // Act
        var result = await _service.DeleteAllCollectionsAsync(
            new DeleteAllCollectionsRequest { AdminPassword = "not-the-account-password" },
            CollectionTestUsers.Principal(userId.ToString()),
            CancellationToken.None);

        // Assert
        result.Success.ShouldBeTrue();
        result.DeletedCount.ShouldBe(0);
        result.Message.ShouldBe("No collections found to delete");
    }

    [Fact(DisplayName = "When collections exist, delete-all returns that count and does not check the password value.")]
    public async Task DeleteAll_Rows_ReturnsCount()
    {
        // Arrange
        var userId = Guid.NewGuid();
        Allow(userId);
        _repository.Setup(r => r.DeleteAllCollectionsAndReturnCountAsync(It.IsAny<CancellationToken>())).ReturnsAsync(4);

        // Act
        var result = await _service.DeleteAllCollectionsAsync(
            new DeleteAllCollectionsRequest { AdminPassword = " " },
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
    }
}
