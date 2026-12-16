using System.Threading;
using System.Threading.Tasks;
using Moq;
using PolyBucket.Api.Features.Comments.GetCommentStatistics.Domain;
using PolyBucket.Api.Features.Comments.GetCommentStatistics.Repository;
using PolyBucket.Api.Features.Comments.Plugins;
using Shouldly;
using Xunit;

namespace PolyBucket.Api.Tests.Features.Comments.GetCommentStatistics.Domain;

public class GetCommentStatisticsServiceTests
{
    [Fact(DisplayName = "When the target type is unknown, the repository is not called.")]
    public async Task GetAsync_InvalidType_DoesNotQuery()
    {
        // Arrange
        var repository = new Mock<IGetCommentStatisticsRepository>();
        var service = new GetCommentStatisticsService(repository.Object);

        // Act
        var result = await service.GetAsync("printer", Guid.NewGuid(), CancellationToken.None);

        // Assert
        result.Statistics.ShouldBeNull();
        result.ErrorMessage.ShouldBe("Invalid target type: printer");
        repository.Verify(r => r.GetCommentStatisticsAsync(It.IsAny<CommentTarget>(), It.IsAny<CancellationToken>()), Times.Never);
    }
}
