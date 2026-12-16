using Moq;
using PolyBucket.Api.Features.Collections.FavoriteCollection.Domain;
using PolyBucket.Api.Features.Collections.FavoriteCollection.Repository;
using Shouldly;
using Xunit;

namespace PolyBucket.Api.Tests.Features.Collections.FavoriteCollection.Domain;

public class FavoriteCollectionCommandHandlerTests
{
    private readonly Mock<ICollectionRepository> _repository = new();

    public FavoriteCollectionCommandHandlerTests()
    {
        _repository
            .Setup(r => r.UpdateCollectionAsync(It.IsAny<Collection>()))
            .ReturnsAsync((Collection collection) => collection);
    }

    [Fact(DisplayName = "When the caller has no user id, favorite returns failure.")]
    public async Task Handle_MissingUser_ReturnsFailure()
    {
        // Act
        var result = await Handler(null).Handle(Command(Guid.NewGuid(), true), CancellationToken.None);

        // Assert
        result.Success.ShouldBeFalse();
        result.Message.ShouldBe("User is not authenticated.");
        _repository.Verify(r => r.UpdateCollectionAsync(It.IsAny<Collection>()), Times.Never);
    }

    [Fact(DisplayName = "When the collection id is unknown, favorite returns failure.")]
    public async Task Handle_UnknownId_ReturnsFailure()
    {
        // Arrange
        var id = Guid.NewGuid();
        _repository.Setup(r => r.GetCollectionByIdAsync(id)).ReturnsAsync((Collection?)null);

        // Act
        var result = await Handler(Guid.NewGuid()).Handle(Command(id, true), CancellationToken.None);

        // Assert
        result.Success.ShouldBeFalse();
        result.Message.ShouldBe("Collection not found.");
    }

    [Fact(DisplayName = "When another user favorites the collection, the message says only your own collections.")]
    public async Task Handle_OtherUser_ReturnsOwnCollectionsMessage()
    {
        // Arrange
        var collection = new Collection { Id = Guid.NewGuid(), OwnerId = Guid.NewGuid(), Name = "Set", Favorite = false };
        _repository.Setup(r => r.GetCollectionByIdAsync(collection.Id)).ReturnsAsync(collection);

        // Act
        var result = await Handler(Guid.NewGuid()).Handle(Command(collection.Id, true), CancellationToken.None);

        // Assert
        result.Success.ShouldBeFalse();
        result.Message.ShouldContain("only favorite your own");
        collection.Favorite.ShouldBeFalse();
    }

    [Fact(DisplayName = "When the owner sets favorite true and then false, the stored flag matches.")]
    public async Task Handle_Owner_SavesFavoriteFlag()
    {
        // Arrange
        var ownerId = Guid.NewGuid();
        var collection = new Collection { Id = Guid.NewGuid(), OwnerId = ownerId, Name = "Set", Favorite = false };
        _repository.Setup(r => r.GetCollectionByIdAsync(collection.Id)).ReturnsAsync(collection);
        var handler = Handler(ownerId);

        // Act
        var added = await handler.Handle(Command(collection.Id, true), CancellationToken.None);
        var removed = await handler.Handle(Command(collection.Id, false), CancellationToken.None);

        // Assert
        added.Success.ShouldBeTrue();
        added.IsFavorite.ShouldBeTrue();
        added.Message.ShouldBe("Collection added to favorites.");
        removed.Success.ShouldBeTrue();
        removed.IsFavorite.ShouldBeFalse();
        removed.Message.ShouldBe("Collection removed from favorites.");
        collection.Favorite.ShouldBeFalse();
    }

    private FavoriteCollectionCommandHandler Handler(Guid? userId) =>
        new(_repository.Object, CollectionTestUsers.Accessor(userId));

    private static FavoriteCollectionCommand Command(Guid id, bool isFavorite) =>
        new() { CollectionId = id, IsFavorite = isFavorite };
}
