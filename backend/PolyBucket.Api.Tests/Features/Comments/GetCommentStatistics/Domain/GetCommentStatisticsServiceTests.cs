using System.Threading;
using System.Threading.Tasks;
using Moq;
using PolyBucket.Api.Features.Comments.Domain;
using PolyBucket.Api.Features.Comments.GetCommentStatistics.Domain;
using PolyBucket.Api.Features.Comments.GetCommentStatistics.Repository;
using PolyBucket.Api.Features.Comments.Plugins;
using PolyBucket.Database.Entities.Comments;
using Shouldly;
using Xunit;

namespace PolyBucket.Api.Tests.Features.Comments.GetCommentStatistics.Domain;

public class GetCommentStatisticsServiceTests
{
    private readonly Mock<IGetCommentStatisticsRepository> _repository = new();
    private readonly Mock<ICommentTargetAccessEvaluator> _targetAccess = new();

    public GetCommentStatisticsServiceTests()
    {
        _targetAccess.Setup(a => a.CanAccessTargetAsync(It.IsAny<CommentTarget>(), It.IsAny<Guid?>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync(true);
    }

  private GetCommentStatisticsService CreateService() =>
        new(_repository.Object, _targetAccess.Object);

    [Fact(DisplayName = "When the target type is unknown, the repository is not called.")]
    public async Task GetAsync_InvalidType_DoesNotQuery()
    {
        // Arrange
        var service = CreateService();

        // Act
        var result = await service.GetAsync("printer", Guid.NewGuid(), Guid.NewGuid(), CancellationToken.None);

        // Assert
        result.Statistics.ShouldBeNull();
        result.ErrorMessage.ShouldBe("Invalid target type: printer");
        _repository.Verify(r => r.GetCommentStatisticsAsync(It.IsAny<CommentTarget>(), It.IsAny<CancellationToken>()), Times.Never);
    }

    [Fact(DisplayName = "When the caller cannot view the target, statistics are not loaded.")]
    public async Task GetAsync_InaccessibleTarget_ReturnsNotFound()
    {
        // Arrange
        _targetAccess.Setup(a => a.CanAccessTargetAsync(It.IsAny<CommentTarget>(), It.IsAny<Guid?>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync(false);
        var service = CreateService();

        // Act
        var result = await service.GetAsync("model", Guid.NewGuid(), Guid.NewGuid(), CancellationToken.None);

        // Assert
        result.NotFound.ShouldBeTrue();
        _repository.Verify(r => r.GetCommentStatisticsAsync(It.IsAny<CommentTarget>(), It.IsAny<CancellationToken>()), Times.Never);
    }
}
