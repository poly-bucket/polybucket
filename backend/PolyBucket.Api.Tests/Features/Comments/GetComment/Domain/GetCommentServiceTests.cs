using System.Collections.Generic;
using System.Threading;
using System.Threading.Tasks;
using Moq;
using PolyBucket.Api.Features.Comments.GetComment.Domain;
using PolyBucket.Api.Features.Comments.GetComment.Repository;
using PolyBucket.Api.Features.Comments.GetCommentsForTarget.Domain;
using PolyBucket.Api.Features.Comments.Plugins;
using Shouldly;
using Xunit;

namespace PolyBucket.Api.Tests.Features.Comments.GetComment.Domain;

public class GetCommentServiceTests
{
    private readonly Mock<IGetCommentRepository> _repository = new();
    private readonly Mock<ICommentResponseMapper> _mapper = new();
    private readonly Guid _userId = Guid.NewGuid();

    [Fact(DisplayName = "When the comment is missing, the result is not found.")]
    public async Task GetAsync_Missing_ReturnsNotFound()
    {
        // Arrange
        var commentId = Guid.NewGuid();
        _repository.Setup(r => r.GetCommentByIdAsync(commentId, It.IsAny<CancellationToken>())).ReturnsAsync((EnhancedComment?)null);
        var service = new GetCommentService(_repository.Object, _mapper.Object);

        // Act
        var result = await service.GetAsync(commentId, _userId, false, false, CancellationToken.None);

        // Assert
        result.NotFound.ShouldBeTrue();
        result.Comment.ShouldBeNull();
    }

    [Fact(DisplayName = "When the comment is hidden and the caller is not a moderator, the result is not found.")]
    public async Task GetAsync_HiddenUser_ReturnsNotFound()
    {
        // Arrange
        var commentId = Guid.NewGuid();
        _repository.Setup(r => r.GetCommentByIdAsync(commentId, It.IsAny<CancellationToken>()))
            .ReturnsAsync(new EnhancedComment { Id = commentId, IsHidden = true });
        var service = new GetCommentService(_repository.Object, _mapper.Object);

        // Act
        var result = await service.GetAsync(commentId, _userId, false, false, CancellationToken.None);

        // Assert
        result.NotFound.ShouldBeTrue();
        _mapper.Verify(m => m.MapAsync(It.IsAny<IReadOnlyList<EnhancedComment>>(), It.IsAny<Guid?>(), It.IsAny<bool>(), It.IsAny<bool>(), It.IsAny<CancellationToken>()), Times.Never);
    }

    [Fact(DisplayName = "When the comment is hidden and the caller is a moderator, the comment is returned.")]
    public async Task GetAsync_HiddenModerator_ReturnsComment()
    {
        // Arrange
        var commentId = Guid.NewGuid();
        var comment = new EnhancedComment { Id = commentId, IsHidden = true };
        _repository.Setup(r => r.GetCommentByIdAsync(commentId, It.IsAny<CancellationToken>())).ReturnsAsync(comment);
        _mapper.Setup(m => m.MapAsync(It.IsAny<IReadOnlyList<EnhancedComment>>(), _userId, false, true, It.IsAny<CancellationToken>()))
            .ReturnsAsync(new List<CommentResponse> { new() { Id = commentId } });
        var service = new GetCommentService(_repository.Object, _mapper.Object);

        // Act
        var result = await service.GetAsync(commentId, _userId, false, true, CancellationToken.None);

        // Assert
        result.NotFound.ShouldBeFalse();
        result.Comment.ShouldNotBeNull();
        result.Comment.Id.ShouldBe(commentId);
    }
}
