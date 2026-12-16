using Moq;
using PolyBucket.Api.Features.Collections.DeleteCollection.Domain;
using PolyBucket.Api.Features.Collections.DeleteCollection.Repository;
using Shouldly;
using Xunit;

namespace PolyBucket.Api.Tests.Features.Collections.DeleteCollection.Domain;

public class DeleteCollectionCommandHandlerTests
{
    private readonly Mock<ICollectionRepository> _repository = new();

    [Fact(DisplayName = "When the caller has no user id, delete throws UnauthorizedAccessException.")]
    public async Task Handle_MissingUser_Throws()
    {
        // Act
        var act = () => Handler(null).Handle(new DeleteCollectionCommand { Id = Guid.NewGuid() }, CancellationToken.None);

        // Assert
        await Should.ThrowAsync<UnauthorizedAccessException>(act);
    }

    [Fact(DisplayName = "When the collection id is unknown, delete does not remove a row.")]
    public async Task Handle_UnknownId_DoesNotDelete()
    {
        // Arrange
        var id = Guid.NewGuid();
        _repository.Setup(r => r.GetCollectionByIdAsync(id)).ReturnsAsync((Collection?)null);

        // Act
        await Handler(Guid.NewGuid()).Handle(new DeleteCollectionCommand { Id = id }, CancellationToken.None);

        // Assert
        _repository.Verify(r => r.DeleteCollectionAsync(It.IsAny<Collection>()), Times.Never);
    }

    [Fact(DisplayName = "When another user deletes the collection, delete throws UnauthorizedAccessException.")]
    public async Task Handle_OtherUser_Throws()
    {
        // Arrange
        var collection = new Collection { Id = Guid.NewGuid(), OwnerId = Guid.NewGuid(), Name = "Kept" };
        _repository.Setup(r => r.GetCollectionByIdAsync(collection.Id)).ReturnsAsync(collection);

        // Act
        var act = () => Handler(Guid.NewGuid()).Handle(new DeleteCollectionCommand { Id = collection.Id }, CancellationToken.None);

        // Assert
        await Should.ThrowAsync<UnauthorizedAccessException>(act);
        _repository.Verify(r => r.DeleteCollectionAsync(It.IsAny<Collection>()), Times.Never);
    }

    [Fact(DisplayName = "When the owner deletes the collection, the repository removes it.")]
    public async Task Handle_Owner_Deletes()
    {
        // Arrange
        var ownerId = Guid.NewGuid();
        var collection = new Collection { Id = Guid.NewGuid(), OwnerId = ownerId, Name = "Gone" };
        _repository.Setup(r => r.GetCollectionByIdAsync(collection.Id)).ReturnsAsync(collection);

        // Act
        await Handler(ownerId).Handle(new DeleteCollectionCommand { Id = collection.Id }, CancellationToken.None);

        // Assert
        _repository.Verify(r => r.DeleteCollectionAsync(collection), Times.Once);
    }

    private DeleteCollectionCommandHandler Handler(Guid? userId) =>
        new(_repository.Object, CollectionTestUsers.Accessor(userId));
}
