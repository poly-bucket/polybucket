using System.Threading;
using System.Threading.Tasks;
using Moq;
using PolyBucket.Api.Features.Comments.DeleteAllCommentsForTarget.Domain;
using PolyBucket.Api.Features.Comments.DeleteAllCommentsForTarget.Repository;
using Shouldly;
using Xunit;

namespace PolyBucket.Api.Tests.Features.Comments.DeleteAllCommentsForTarget.Domain;

public class DeleteAllCommentsForTargetServiceTests
{
    private readonly Mock<IDeleteAllCommentsForTargetRepository> _repository = new();

    [Fact(DisplayName = "When the target type is unknown, deletion does not run.")]
    public async Task DeleteAllAsync_InvalidType_ReturnsError()
    {
        // Arrange
        var service = new DeleteAllCommentsForTargetService(_repository.Object);

        // Act
        var result = await service.DeleteAllAsync("printer", Guid.NewGuid(), Guid.NewGuid(), CancellationToken.None);

        // Assert
        result.Success.ShouldBeFalse();
        result.ErrorMessage.ShouldBe("Invalid target type: printer");
        _repository.Verify(r => r.DeleteAllCommentsForTargetAsync(It.IsAny<CommentTarget>(), It.IsAny<Guid>(), It.IsAny<CancellationToken>()), Times.Never);
    }

    [Fact(DisplayName = "When the repository cannot delete the comments, the result explains the failure.")]
    public async Task DeleteAllAsync_RepositoryFalse_ReturnsUnable()
    {
        // Arrange
        _repository.Setup(r => r.DeleteAllCommentsForTargetAsync(It.IsAny<CommentTarget>(), It.IsAny<Guid>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync(false);
        var service = new DeleteAllCommentsForTargetService(_repository.Object);

        // Act
        var result = await service.DeleteAllAsync("model", Guid.NewGuid(), Guid.NewGuid(), CancellationToken.None);

        // Assert
        result.Success.ShouldBeFalse();
        result.ErrorMessage.ShouldBe("Unable to delete comments");
    }
}
