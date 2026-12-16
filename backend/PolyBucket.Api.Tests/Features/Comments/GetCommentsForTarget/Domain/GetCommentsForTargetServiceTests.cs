using System.Collections.Generic;
using System.Threading;
using System.Threading.Tasks;
using Moq;
using PolyBucket.Api.Features.Comments.GetCommentsForTarget.Domain;
using PolyBucket.Api.Features.Comments.GetCommentsForTarget.Repository;
using PolyBucket.Api.Features.Comments.Plugins;
using Shouldly;
using Xunit;

namespace PolyBucket.Api.Tests.Features.Comments.GetCommentsForTarget.Domain;

public class GetCommentsForTargetServiceTests
{
    private readonly Mock<IGetCommentsForTargetRepository> _repository = new();
    private readonly Mock<ICommentResponseMapper> _mapper = new();

    public GetCommentsForTargetServiceTests()
    {
        _repository.Setup(r => r.GetCommentsForTargetAsync(It.IsAny<CommentTarget>(), It.IsAny<bool>(), It.IsAny<int>(), It.IsAny<int>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync(new List<EnhancedComment>());
        _repository.Setup(r => r.GetCommentCountForTargetAsync(It.IsAny<CommentTarget>(), It.IsAny<bool>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync(0);
        _repository.Setup(r => r.GetCommentStatisticsAsync(It.IsAny<CommentTarget>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync(new CommentStatistics());
        _mapper.Setup(m => m.MapAsync(It.IsAny<IReadOnlyList<EnhancedComment>>(), It.IsAny<Guid?>(), It.IsAny<bool>(), true, It.IsAny<CancellationToken>()))
            .ReturnsAsync(new List<CommentResponse>());
    }

    [Fact(DisplayName = "When the target type is unknown, the repository is not called.")]
    public async Task GetAsync_InvalidType_ReturnsError()
    {
        // Arrange
        var service = new GetCommentsForTargetService(_repository.Object, _mapper.Object);

        // Act
        var result = await service.GetAsync("printer", Guid.NewGuid(), 1, 20, false, false, null, false, CancellationToken.None);

        // Assert
        result.Page.ShouldBeNull();
        result.ErrorMessage.ShouldBe("Invalid target type: printer");
        _repository.Verify(r => r.GetCommentsForTargetAsync(It.IsAny<CommentTarget>(), It.IsAny<bool>(), It.IsAny<int>(), It.IsAny<int>(), It.IsAny<CancellationToken>()), Times.Never);
    }

    [Theory(DisplayName = "When paging is out of range, the repository is not called.")]
    [InlineData(0, 20)]
    [InlineData(1, 0)]
    [InlineData(1, 101)]
    public async Task GetAsync_InvalidPage_ReturnsError(int page, int pageSize)
    {
        // Arrange
        var service = new GetCommentsForTargetService(_repository.Object, _mapper.Object);

        // Act
        var result = await service.GetAsync("model", Guid.NewGuid(), page, pageSize, false, false, null, false, CancellationToken.None);

        // Assert
        result.Page.ShouldBeNull();
        result.ErrorMessage.ShouldNotBeNull();
        result.ErrorMessage.ShouldContain("Page must be at least 1");
        _repository.Verify(r => r.GetCommentsForTargetAsync(It.IsAny<CommentTarget>(), It.IsAny<bool>(), It.IsAny<int>(), It.IsAny<int>(), It.IsAny<CancellationToken>()), Times.Never);
    }

    [Fact(DisplayName = "When a user asks for hidden comments, hidden comments stay excluded.")]
    public async Task GetAsync_IncludeHidden_RequiresModerator()
    {
        // Arrange
        var service = new GetCommentsForTargetService(_repository.Object, _mapper.Object);
        var targetId = Guid.NewGuid();

        // Act
        var userResult = await service.GetAsync("model", targetId, 1, 20, true, false, null, false, CancellationToken.None);
        var moderatorResult = await service.GetAsync("model", targetId, 1, 20, true, true, null, false, CancellationToken.None);

        // Assert
        userResult.ErrorMessage.ShouldBeNull();
        moderatorResult.ErrorMessage.ShouldBeNull();
        _repository.Verify(r => r.GetCommentsForTargetAsync(It.IsAny<CommentTarget>(), false, 1, 20, It.IsAny<CancellationToken>()), Times.Once);
        _repository.Verify(r => r.GetCommentsForTargetAsync(It.IsAny<CommentTarget>(), true, 1, 20, It.IsAny<CancellationToken>()), Times.Once);
    }
}
