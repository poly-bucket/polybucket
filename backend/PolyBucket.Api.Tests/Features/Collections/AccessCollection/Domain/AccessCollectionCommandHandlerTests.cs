using Microsoft.AspNetCore.Http;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Logging.Abstractions;
using Moq;
using PolyBucket.Api.Features.ACL.Domain;
using PolyBucket.Api.Features.ACL.Services;
using PolyBucket.Api.Features.Authentication.Services;
using PolyBucket.Api.Features.Collections.AccessCollection.Domain;
using PolyBucket.Api.Features.Collections.AccessCollection.Repository;
using PolyBucket.Api.Features.Models.GetModelThumbnail.Domain;
using Shouldly;
using Xunit;

namespace PolyBucket.Api.Tests.Features.Collections.AccessCollection.Domain;

public class AccessCollectionCommandHandlerTests
{
    private readonly Mock<ICollectionRepository> _repository = new();
    private readonly Mock<IPasswordHasher> _hasher = new();
    private readonly Mock<IThumbnailUrlResolver> _thumbnails = new();
    private readonly Mock<IPermissionService> _permissions = new();

    [Fact(DisplayName = "When the collection is public, access succeeds and the DTO has no password hash.")]
    public async Task Handle_Public_ReturnsCollectionWithoutHash()
    {
        // Arrange
        var collection = Collection(CollectionVisibility.Public, passwordHash: "stored-hash-value");
        _repository.Setup(r => r.GetCollectionByIdAsync(collection.Id)).ReturnsAsync(collection);
        var handler = Handler(userId: null);

        // Act
        var result = await handler.Handle(Command(collection.Id), CancellationToken.None);

        // Assert
        result.Success.ShouldBeTrue();
        result.Collection.ShouldNotBeNull();
        result.Collection.IsPasswordProtected.ShouldBeTrue();
        JsonContainsHash(result).ShouldBeFalse();
    }

    [Fact(DisplayName = "When the caller owns a private collection, access succeeds.")]
    public async Task Handle_PrivateOwner_ReturnsCollection()
    {
        // Arrange
        var ownerId = Guid.NewGuid();
        var collection = Collection(CollectionVisibility.Private, ownerId);
        _repository.Setup(r => r.GetCollectionByIdAsync(collection.Id)).ReturnsAsync(collection);

        // Act
        var result = await Handler(ownerId).Handle(Command(collection.Id), CancellationToken.None);

        // Assert
        result.Success.ShouldBeTrue();
        result.Collection!.Id.ShouldBe(collection.Id);
    }

    [Fact(DisplayName = "When another user requests a private collection, access fails.")]
    public async Task Handle_PrivateOtherUser_Fails()
    {
        // Arrange
        var collection = Collection(CollectionVisibility.Private, Guid.NewGuid());
        _repository.Setup(r => r.GetCollectionByIdAsync(collection.Id)).ReturnsAsync(collection);

        // Act
        var result = await Handler(Guid.NewGuid()).Handle(Command(collection.Id), CancellationToken.None);

        // Assert
        result.Success.ShouldBeFalse();
        result.Collection.ShouldBeNull();
        result.Message.ShouldBe("This collection is private");
    }

    [Fact(DisplayName = "When an unlisted collection has a hash and the password is empty, access requires a password.")]
    public async Task Handle_UnlistedEmptyPassword_RequiresPassword()
    {
        // Arrange
        var collection = Collection(CollectionVisibility.Unlisted, Guid.NewGuid(), "stored-hash-value");
        _repository.Setup(r => r.GetCollectionByIdAsync(collection.Id)).ReturnsAsync(collection);

        // Act
        var result = await Handler(Guid.NewGuid()).Handle(Command(collection.Id, password: null), CancellationToken.None);

        // Assert
        result.Success.ShouldBeFalse();
        result.RequiresPassword.ShouldBeTrue();
        result.Message.ShouldBe("Password required to access this collection");
    }

    [Fact(DisplayName = "When an unlisted collection password is wrong, access requires a password and logs a warning.")]
    public async Task Handle_UnlistedWrongPassword_RequiresPassword()
    {
        // Arrange
        var collection = Collection(CollectionVisibility.Unlisted, Guid.NewGuid(), "stored-hash-value");
        var logger = new Mock<ILogger<AccessCollectionCommandHandler>>();
        _repository.Setup(r => r.GetCollectionByIdAsync(collection.Id)).ReturnsAsync(collection);
        _hasher.Setup(h => h.VerifyPassword("wrong", "stored-hash-value")).Returns(false);

        // Act
        var result = await Handler(Guid.NewGuid(), logger.Object).Handle(Command(collection.Id, "wrong"), CancellationToken.None);

        // Assert
        result.Success.ShouldBeFalse();
        result.RequiresPassword.ShouldBeTrue();
        result.Message.ShouldBe("Incorrect password");
        logger.Verify(
            l => l.Log(
                LogLevel.Warning,
                It.IsAny<EventId>(),
                It.Is<It.IsAnyType>((v, _) => v.ToString()!.Contains(collection.Id.ToString())),
                It.IsAny<Exception?>(),
                It.IsAny<Func<It.IsAnyType, Exception?, string>>()),
            Times.Once);
    }

    [Fact(DisplayName = "When an unlisted collection password is correct, access succeeds and the DTO has no hash.")]
    public async Task Handle_UnlistedCorrectPassword_ReturnsCollectionWithoutHash()
    {
        // Arrange
        var collection = Collection(CollectionVisibility.Unlisted, Guid.NewGuid(), "stored-hash-value");
        _repository.Setup(r => r.GetCollectionByIdAsync(collection.Id)).ReturnsAsync(collection);
        _hasher.Setup(h => h.VerifyPassword("right", "stored-hash-value")).Returns(true);

        // Act
        var result = await Handler(Guid.NewGuid()).Handle(Command(collection.Id, "right"), CancellationToken.None);

        // Assert
        result.Success.ShouldBeTrue();
        result.Collection.ShouldNotBeNull();
        JsonContainsHash(result).ShouldBeFalse();
    }

    [Fact(DisplayName = "When the owner opens a password-protected unlisted collection, the password is not checked.")]
    public async Task Handle_UnlistedOwner_SkipsPassword()
    {
        // Arrange
        var ownerId = Guid.NewGuid();
        var collection = Collection(CollectionVisibility.Unlisted, ownerId, "stored-hash-value");
        _repository.Setup(r => r.GetCollectionByIdAsync(collection.Id)).ReturnsAsync(collection);

        // Act
        var result = await Handler(ownerId).Handle(Command(collection.Id), CancellationToken.None);

        // Assert
        result.Success.ShouldBeTrue();
        _hasher.Verify(h => h.VerifyPassword(It.IsAny<string>(), It.IsAny<string>()), Times.Never);
    }

    [Fact(DisplayName = "When the collection id is unknown, access fails.")]
    public async Task Handle_UnknownId_Fails()
    {
        // Arrange
        var id = Guid.NewGuid();
        _repository.Setup(r => r.GetCollectionByIdAsync(id)).ReturnsAsync((Collection?)null);

        // Act
        var result = await Handler(null).Handle(Command(id), CancellationToken.None);

        // Assert
        result.Success.ShouldBeFalse();
        result.Message.ShouldBe("Collection not found");
    }

    private AccessCollectionCommandHandler Handler(Guid? userId, ILogger<AccessCollectionCommandHandler>? logger = null)
    {
        _permissions
            .Setup(p => p.HasPermissionAsync(It.IsAny<Guid>(), PermissionConstants.MODEL_VIEW_PRIVATE))
            .ReturnsAsync(false);
        return new AccessCollectionCommandHandler(
            _repository.Object,
            CollectionTestUsers.Accessor(userId),
            _hasher.Object,
            _thumbnails.Object,
            _permissions.Object,
            logger ?? NullLogger<AccessCollectionCommandHandler>.Instance);
    }

    private static AccessCollectionCommand Command(Guid id, string? password = null) =>
        new() { CollectionId = id, Password = password };

    private static Collection Collection(CollectionVisibility visibility, Guid? ownerId = null, string? passwordHash = null) =>
        new()
        {
            Id = Guid.NewGuid(),
            Name = "Set",
            Visibility = visibility,
            OwnerId = ownerId ?? Guid.NewGuid(),
            PasswordHash = passwordHash,
            CollectionModels = []
        };

    private static bool JsonContainsHash(AccessCollectionResponse result)
    {
        var json = System.Text.Json.JsonSerializer.Serialize(result.Collection);
        return json.Contains("passwordHash", StringComparison.OrdinalIgnoreCase)
            || json.Contains("stored-hash-value", StringComparison.Ordinal);
    }
}
