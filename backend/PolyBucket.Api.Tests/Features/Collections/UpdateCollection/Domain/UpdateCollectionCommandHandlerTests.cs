using Moq;
using PolyBucket.Api.Common.Services;
using PolyBucket.Api.Features.Authentication.Services;
using PolyBucket.Api.Features.Collections.UpdateCollection.Domain;
using PolyBucket.Api.Features.Collections.UpdateCollection.Repository;
using Shouldly;
using Xunit;

namespace PolyBucket.Api.Tests.Features.Collections.UpdateCollection.Domain;

public class UpdateCollectionCommandHandlerTests
{
    private readonly Mock<ICollectionRepository> _repository = new();
    private readonly Mock<IPasswordHasher> _hasher = new();
    private readonly Mock<IAvatarSvgValidator> _avatars = new();

    public UpdateCollectionCommandHandlerTests()
    {
        _hasher.Setup(h => h.GenerateSalt()).Returns("salt");
        _hasher.Setup(h => h.HashPassword("new-secret", "salt")).Returns("new-hash");
        _repository
            .Setup(r => r.UpdateCollectionAsync(It.IsAny<Collection>()))
            .ReturnsAsync((Collection collection) => collection);
    }

    [Fact(DisplayName = "When the caller has no user id, update throws UnauthorizedAccessException.")]
    public async Task Handle_MissingUser_Throws()
    {
        // Act
        var act = () => Handler(null).Handle(new UpdateCollectionCommand { Id = Guid.NewGuid() }, CancellationToken.None);

        // Assert
        await Should.ThrowAsync<UnauthorizedAccessException>(act);
    }

    [Fact(DisplayName = "When the collection id is unknown, update throws KeyNotFoundException.")]
    public async Task Handle_UnknownId_Throws()
    {
        // Arrange
        var id = Guid.NewGuid();
        _repository.Setup(r => r.GetCollectionByIdAsync(id)).ReturnsAsync((Collection?)null);

        // Act
        var act = () => Handler(Guid.NewGuid()).Handle(new UpdateCollectionCommand { Id = id }, CancellationToken.None);

        // Assert
        await Should.ThrowAsync<KeyNotFoundException>(act);
    }

    [Fact(DisplayName = "When another user updates the collection, update throws UnauthorizedAccessException.")]
    public async Task Handle_OtherUser_Throws()
    {
        // Arrange
        var collection = Existing(Guid.NewGuid());
        _repository.Setup(r => r.GetCollectionByIdAsync(collection.Id)).ReturnsAsync(collection);

        // Act
        var act = () => Handler(Guid.NewGuid()).Handle(new UpdateCollectionCommand { Id = collection.Id, Name = "New" }, CancellationToken.None);

        // Assert
        await Should.ThrowAsync<UnauthorizedAccessException>(act);
        collection.Name.ShouldBe("Kept");
    }

    [Fact(DisplayName = "When name, description, and visibility are null, the stored values stay.")]
    public async Task Handle_NullFields_KeepStoredValues()
    {
        // Arrange
        var ownerId = Guid.NewGuid();
        var collection = Existing(ownerId);
        _repository.Setup(r => r.GetCollectionByIdAsync(collection.Id)).ReturnsAsync(collection);

        // Act
        await Handler(ownerId).Handle(new UpdateCollectionCommand { Id = collection.Id }, CancellationToken.None);

        // Assert
        collection.Name.ShouldBe("Kept");
        collection.Description.ShouldBe("Desc");
        collection.Visibility.ShouldBe(CollectionVisibility.Private);
    }

    [Fact(DisplayName = "When an unlisted collection receives a new password, the hash is replaced.")]
    public async Task Handle_NewPassword_ReplacesHash()
    {
        // Arrange
        var ownerId = Guid.NewGuid();
        var collection = Existing(ownerId, CollectionVisibility.Unlisted, "old-hash");
        _repository.Setup(r => r.GetCollectionByIdAsync(collection.Id)).ReturnsAsync(collection);

        // Act
        await Handler(ownerId).Handle(new UpdateCollectionCommand
        {
            Id = collection.Id,
            Visibility = CollectionVisibility.Unlisted,
            Password = "new-secret"
        }, CancellationToken.None);

        // Assert
        collection.PasswordHash.ShouldBe("new-hash");
    }

    [Fact(DisplayName = "When visibility becomes unlisted without a password, the hash is cleared.")]
    public async Task Handle_UnlistedWithoutPassword_ClearsHash()
    {
        // Arrange
        var ownerId = Guid.NewGuid();
        var collection = Existing(ownerId, CollectionVisibility.Private, "old-hash");
        _repository.Setup(r => r.GetCollectionByIdAsync(collection.Id)).ReturnsAsync(collection);

        // Act
        await Handler(ownerId).Handle(new UpdateCollectionCommand
        {
            Id = collection.Id,
            Visibility = CollectionVisibility.Unlisted
        }, CancellationToken.None);

        // Assert
        collection.PasswordHash.ShouldBeNull();
    }

    [Fact(DisplayName = "When visibility becomes public or private, the hash is cleared.")]
    public async Task Handle_PublicOrPrivate_ClearsHash()
    {
        // Arrange
        var ownerId = Guid.NewGuid();
        var publicCollection = Existing(ownerId, CollectionVisibility.Unlisted, "old-hash");
        var privateCollection = Existing(ownerId, CollectionVisibility.Unlisted, "old-hash");
        _repository.Setup(r => r.GetCollectionByIdAsync(publicCollection.Id)).ReturnsAsync(publicCollection);
        _repository.Setup(r => r.GetCollectionByIdAsync(privateCollection.Id)).ReturnsAsync(privateCollection);
        var handler = Handler(ownerId);

        // Act
        await handler.Handle(new UpdateCollectionCommand { Id = publicCollection.Id, Visibility = CollectionVisibility.Public }, CancellationToken.None);
        await handler.Handle(new UpdateCollectionCommand { Id = privateCollection.Id, Visibility = CollectionVisibility.Private }, CancellationToken.None);

        // Assert
        publicCollection.PasswordHash.ShouldBeNull();
        privateCollection.PasswordHash.ShouldBeNull();
    }

    [Fact(DisplayName = "When the avatar is invalid, update throws ArgumentException.")]
    public async Task Handle_InvalidAvatar_Throws()
    {
        // Arrange
        var ownerId = Guid.NewGuid();
        var collection = Existing(ownerId);
        _repository.Setup(r => r.GetCollectionByIdAsync(collection.Id)).ReturnsAsync(collection);
        _avatars
            .Setup(v => v.TryValidate(It.IsAny<string?>(), out It.Ref<string?>.IsAny, out It.Ref<string?>.IsAny))
            .Returns(false);

        // Act
        var act = () => Handler(ownerId).Handle(new UpdateCollectionCommand
        {
            Id = collection.Id,
            Avatar = "https://example.com/a.svg"
        }, CancellationToken.None);

        // Assert
        await Should.ThrowAsync<ArgumentException>(act);
    }

    private UpdateCollectionCommandHandler Handler(Guid? userId) =>
        new(_repository.Object, CollectionTestUsers.Accessor(userId), _hasher.Object, _avatars.Object);

    private static Collection Existing(
        Guid ownerId,
        CollectionVisibility visibility = CollectionVisibility.Private,
        string? passwordHash = null) =>
        new()
        {
            Id = Guid.NewGuid(),
            Name = "Kept",
            Description = "Desc",
            Visibility = visibility,
            PasswordHash = passwordHash,
            OwnerId = ownerId
        };
}
