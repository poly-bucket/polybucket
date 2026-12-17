using Moq;
using PolyBucket.Api.Features.Federation.DeleteFederatedInstance.Domain;
using PolyBucket.Api.Features.Federation.DeleteFederatedInstance.Repository;
using PolyBucket.Database.Entities.Federation;
using Shouldly;

namespace PolyBucket.Api.Tests.Features.Federation.DeleteFederatedInstance;

public class DeleteFederatedInstanceServiceTests
{
    private readonly Mock<IDeleteFederatedInstanceRepository> _repository = new();

    [Fact(DisplayName = "Delete returns NotFound and skips the repository delete when the peer is missing.")]
    public async Task Delete_MissingInstance_ReturnsNotFound()
    {
        // Arrange
        var id = Guid.NewGuid();
        _repository.Setup(r => r.GetAsync(id, It.IsAny<CancellationToken>())).ReturnsAsync((FederatedInstance?)null);
        var service = new DeleteFederatedInstanceService(_repository.Object);

        // Act
        var outcome = await service.DeleteAsync(id);

        // Assert
        outcome.ShouldBe(DeleteFederatedInstanceOutcome.NotFound);
        _repository.Verify(r => r.DeleteAsync(It.IsAny<Guid>(), It.IsAny<CancellationToken>()), Times.Never);
    }

    [Fact(DisplayName = "Delete returns Deleted and calls the repository delete once when the peer exists.")]
    public async Task Delete_ExistingInstance_ReturnsDeleted()
    {
        // Arrange
        var instance = new FederatedInstance { Id = Guid.NewGuid(), Name = "Peer", BaseUrl = "https://peer.example.com" };
        _repository.Setup(r => r.GetAsync(instance.Id, It.IsAny<CancellationToken>())).ReturnsAsync(instance);
        var service = new DeleteFederatedInstanceService(_repository.Object);

        // Act
        var outcome = await service.DeleteAsync(instance.Id);

        // Assert
        outcome.ShouldBe(DeleteFederatedInstanceOutcome.Deleted);
        _repository.Verify(r => r.DeleteAsync(instance.Id, It.IsAny<CancellationToken>()), Times.Once);
    }
}
