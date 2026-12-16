using Moq;
using PolyBucket.Api.Features.Collections.RemoveModelFromCollection.Domain;
using PolyBucket.Api.Features.Collections.RemoveModelFromCollection.Repository;
using Shouldly;
using Xunit;

namespace PolyBucket.Api.Tests.Features.Collections.RemoveModelFromCollection.Domain;

public class RemoveModelFromCollectionCommandHandlerTests
{
    private readonly Mock<ICollectionRepository> _repository = new();

    [Fact(DisplayName = "When the caller has no user id, remove throws UnauthorizedAccessException.")]
    public async Task Handle_MissingUser_Throws()
    {
        // Act
        var act = () => Handler(null).Handle(Command(Guid.NewGuid(), Guid.NewGuid()), CancellationToken.None);

        // Assert
        await Should.ThrowAsync<UnauthorizedAccessException>(act);
    }

    [Fact(DisplayName = "When the collection id is unknown, remove throws KeyNotFoundException.")]
    public async Task Handle_UnknownCollection_Throws()
    {
        // Arrange
        var collectionId = Guid.NewGuid();
        _repository.Setup(r => r.GetCollectionByIdAsync(collectionId)).ReturnsAsync((Collection?)null);

        // Act
        var act = () => Handler(Guid.NewGuid()).Handle(Command(collectionId, Guid.NewGuid()), CancellationToken.None);

        // Assert
        await Should.ThrowAsync<KeyNotFoundException>(act);
    }

    [Fact(DisplayName = "When another user removes a model, remove throws UnauthorizedAccessException.")]
    public async Task Handle_OtherUser_Throws()
    {
        // Arrange
        var collection = OwnedBy(Guid.NewGuid());
        _repository.Setup(r => r.GetCollectionByIdAsync(collection.Id)).ReturnsAsync(collection);

        // Act
        var act = () => Handler(Guid.NewGuid()).Handle(Command(collection.Id, Guid.NewGuid()), CancellationToken.None);

        // Assert
        await Should.ThrowAsync<UnauthorizedAccessException>(act);
    }

    [Fact(DisplayName = "When the model is not linked, remove throws InvalidOperationException.")]
    public async Task Handle_NotLinked_Throws()
    {
        // Arrange
        var ownerId = Guid.NewGuid();
        var collection = OwnedBy(ownerId);
        var modelId = Guid.NewGuid();
        _repository.Setup(r => r.GetCollectionByIdAsync(collection.Id)).ReturnsAsync(collection);
        _repository.Setup(r => r.IsModelInCollectionAsync(collection.Id, modelId)).ReturnsAsync(false);

        // Act
        var act = () => Handler(ownerId).Handle(Command(collection.Id, modelId), CancellationToken.None);

        // Assert
        await Should.ThrowAsync<InvalidOperationException>(act);
        _repository.Verify(r => r.RemoveModelFromCollectionAsync(It.IsAny<Guid>(), It.IsAny<Guid>()), Times.Never);
    }

    [Fact(DisplayName = "When the model is linked, remove deletes the link.")]
    public async Task Handle_Linked_Removes()
    {
        // Arrange
        var ownerId = Guid.NewGuid();
        var collection = OwnedBy(ownerId);
        var modelId = Guid.NewGuid();
        _repository.Setup(r => r.GetCollectionByIdAsync(collection.Id)).ReturnsAsync(collection);
        _repository.Setup(r => r.IsModelInCollectionAsync(collection.Id, modelId)).ReturnsAsync(true);

        // Act
        await Handler(ownerId).Handle(Command(collection.Id, modelId), CancellationToken.None);

        // Assert
        _repository.Verify(r => r.RemoveModelFromCollectionAsync(collection.Id, modelId), Times.Once);
    }

    private RemoveModelFromCollectionCommandHandler Handler(Guid? userId) =>
        new(_repository.Object, CollectionTestUsers.Accessor(userId));

    private static RemoveModelFromCollectionCommand Command(Guid collectionId, Guid modelId) =>
        new() { CollectionId = collectionId, ModelId = modelId };

    private static Collection OwnedBy(Guid ownerId) =>
        new() { Id = Guid.NewGuid(), OwnerId = ownerId, Name = "Set" };
}
