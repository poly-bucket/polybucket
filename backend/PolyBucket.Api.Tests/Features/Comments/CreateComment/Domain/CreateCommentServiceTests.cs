using System.Collections.Generic;
using System.Threading;
using System.Threading.Tasks;
using Moq;
using PolyBucket.Api.Features.Comments.CreateComment.Domain;
using PolyBucket.Api.Features.Comments.CreateComment.Repository;
using PolyBucket.Api.Features.Comments.GetCommentsForTarget.Domain;
using PolyBucket.Api.Features.Comments.Plugins;
using Shouldly;
using Xunit;

namespace PolyBucket.Api.Tests.Features.Comments.CreateComment.Domain;

public class CreateCommentServiceTests
{
    private readonly Mock<ICreateCommentRepository> _repository = new();
    private readonly Mock<ICommentResponseMapper> _mapper = new();
    private readonly Guid _userId = Guid.NewGuid();

    [Fact(DisplayName = "When the repository rejects the comment, the error message is returned.")]
    public async Task CreateAsync_InvalidOperation_ReturnsError()
    {
        // Arrange
        var target = CommentTarget.ForModel(Guid.NewGuid());
        _repository.Setup(r => r.AddCommentAsync(target, _userId, "hi", null, It.IsAny<CancellationToken>()))
            .ThrowsAsync(new InvalidOperationException("Parent comment not found"));
        var service = new CreateCommentService(_repository.Object, _mapper.Object);

        // Act
        var result = await service.CreateAsync(_userId, target, "hi", null, false, CancellationToken.None);

        // Assert
        result.Comment.ShouldBeNull();
        result.ErrorMessage.ShouldBe("Parent comment not found");
        _mapper.Verify(m => m.MapAsync(It.IsAny<IReadOnlyList<EnhancedComment>>(), It.IsAny<Guid?>(), It.IsAny<bool>(), It.IsAny<bool>(), It.IsAny<CancellationToken>()), Times.Never);
    }

    [Fact(DisplayName = "When the comment is stored, the mapped comment is returned.")]
    public async Task CreateAsync_Success_ReturnsMappedComment()
    {
        // Arrange
        var target = CommentTarget.ForModel(Guid.NewGuid());
        var comment = new EnhancedComment { Id = Guid.NewGuid(), Content = "hi" };
        var mapped = new CommentResponse { Id = comment.Id, Content = "hi" };
        _repository.Setup(r => r.AddCommentAsync(target, _userId, "hi", null, It.IsAny<CancellationToken>())).ReturnsAsync(comment);
        _mapper.Setup(m => m.MapAsync(It.IsAny<IReadOnlyList<EnhancedComment>>(), _userId, false, false, It.IsAny<CancellationToken>()))
            .ReturnsAsync(new List<CommentResponse> { mapped });
        var service = new CreateCommentService(_repository.Object, _mapper.Object);

        // Act
        var result = await service.CreateAsync(_userId, target, "hi", null, false, CancellationToken.None);

        // Assert
        result.ErrorMessage.ShouldBeNull();
        result.Comment.ShouldNotBeNull();
        result.Comment.Id.ShouldBe(comment.Id);
    }
}
