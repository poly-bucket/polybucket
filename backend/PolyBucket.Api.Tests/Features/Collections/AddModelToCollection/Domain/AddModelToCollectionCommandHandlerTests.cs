using Moq;
using PolyBucket.Api.Features.Collections.AddModelToCollection.Domain;
using PolyBucket.Api.Features.Collections.AddModelToCollection.Repository;
using Shouldly;
using Xunit;

namespace PolyBucket.Api.Tests.Features.Collections.AddModelToCollection.Domain;

public class AddModelToCollectionCommandHandlerTests
{
    private readonly Mock<ICollectionRepository> _repository = new();

    [Fact(DisplayName = "When the caller has no user id, add throws UnauthorizedAccessException.")]
    public async Task Handle_MissingUser_Throws()
    {
        // Act
        var act = () => Handler(null).Handle(Command(Guid.NewGuid(), Guid.NewGuid()), CancellationToken.None);

        // Assert
        await Should.ThrowAsync<UnauthorizedAccessException>(act);
    }

    [Fact(DisplayName = "When the collection id is unknown, add throws KeyNotFoundException.")]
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

    [Fact(DisplayName = "When another user adds a model, add throws UnauthorizedAccessException.")]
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

    [Fact(DisplayName = "When the model id is unknown, add throws KeyNotFoundException.")]
    public async Task Handle_UnknownModel_Throws()
    {
        // Arrange
        var ownerId = Guid.NewGuid();
        var collection = OwnedBy(ownerId);
        var modelId = Guid.NewGuid();
        _repository.Setup(r => r.GetCollectionByIdAsync(collection.Id)).ReturnsAsync(collection);
        _repository.Setup(r => r.ModelExistsAsync(modelId)).ReturnsAsync(false);

        // Act
        var act = () => Handler(ownerId).Handle(Command(collection.Id, modelId), CancellationToken.None);

        // Assert
        await Should.ThrowAsync<KeyNotFoundException>(act);
    }

    [Fact(DisplayName = "When the model is already in the collection, add throws InvalidOperationException.")]
    public async Task Handle_AlreadyInCollection_Throws()
    {
        // Arrange
        var ownerId = Guid.NewGuid();
        var collection = OwnedBy(ownerId);
        var modelId = Guid.NewGuid();
        _repository.Setup(r => r.GetCollectionByIdAsync(collection.Id)).ReturnsAsync(collection);
        _repository.Setup(r => r.ModelExistsAsync(modelId)).ReturnsAsync(true);
        _repository.Setup(r => r.IsModelInCollectionAsync(collection.Id, modelId)).ReturnsAsync(true);

        // Act
        var act = () => Handler(ownerId).Handle(Command(collection.Id, modelId), CancellationToken.None);

        // Assert
        await Should.ThrowAsync<InvalidOperationException>(act);
        _repository.Verify(r => r.AddModelToCollectionAsync(It.IsAny<Guid>(), It.IsAny<Guid>()), Times.Never);
    }

    [Fact(DisplayName = "When the model is not in the collection, add stores the link.")]
    public async Task Handle_FirstAdd_CallsRepository()
    {
        // Arrange
        var ownerId = Guid.NewGuid();
        var collection = OwnedBy(ownerId);
        var modelId = Guid.NewGuid();
        _repository.Setup(r => r.GetCollectionByIdAsync(collection.Id)).ReturnsAsync(collection);
        _repository.Setup(r => r.ModelExistsAsync(modelId)).ReturnsAsync(true);
        _repository.Setup(r => r.IsModelInCollectionAsync(collection.Id, modelId)).ReturnsAsync(false);

        // Act
        await Handler(ownerId).Handle(Command(collection.Id, modelId), CancellationToken.None);

        // Assert
        _repository.Verify(r => r.AddModelToCollectionAsync(collection.Id, modelId), Times.Once);
    }

    private AddModelToCollectionCommandHandler Handler(Guid? userId) =>
        new(_repository.Object, CollectionTestUsers.Accessor(userId));

    private static AddModelToCollectionCommand Command(Guid collectionId, Guid modelId) =>
        new() { CollectionId = collectionId, ModelId = modelId };

    private static Collection OwnedBy(Guid ownerId) =>
        new() { Id = Guid.NewGuid(), OwnerId = ownerId, Name = "Set" };
}
