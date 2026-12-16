using System.Threading;
using System.Threading.Tasks;
using Moq;
using PolyBucket.Api.Features.Comments.GetCommentsForTarget.Domain;
using PolyBucket.Api.Features.Comments.Plugins;
using PolyBucket.Api.Features.Comments.UpdateComment.Domain;
using PolyBucket.Api.Features.Comments.UpdateComment.Repository;
using Shouldly;
using Xunit;

namespace PolyBucket.Api.Tests.Features.Comments.UpdateComment.Domain;

public class UpdateCommentServiceTests
{
    private readonly Mock<IUpdateCommentRepository> _repository = new();
    private readonly Mock<ICommentResponseMapper> _mapper = new();
    private readonly Guid _userId = Guid.NewGuid();

    [Fact(DisplayName = "When the caller cannot edit the comment, the result is forbidden.")]
    public async Task UpdateAsync_Unauthorized_SetsForbidden()
    {
        // Arrange
        var commentId = Guid.NewGuid();
        _repository.Setup(r => r.UpdateCommentAsync(commentId, _userId, "next", It.IsAny<CancellationToken>()))
            .ThrowsAsync(new UnauthorizedAccessException("User cannot edit this comment"));
        var service = new UpdateCommentService(_repository.Object, _mapper.Object);

        // Act
        var result = await service.UpdateAsync(commentId, _userId, "next", false, CancellationToken.None);

        // Assert
        result.Forbidden.ShouldBeTrue();
        result.ErrorMessage.ShouldBeNull();
        result.Comment.ShouldBeNull();
    }

    [Fact(DisplayName = "When the comment cannot be updated, the error message is returned.")]
    public async Task UpdateAsync_InvalidOperation_ReturnsError()
    {
        // Arrange
        var commentId = Guid.NewGuid();
        _repository.Setup(r => r.UpdateCommentAsync(commentId, _userId, "next", It.IsAny<CancellationToken>()))
            .ThrowsAsync(new InvalidOperationException("Comment not found"));
        var service = new UpdateCommentService(_repository.Object, _mapper.Object);

        // Act
        var result = await service.UpdateAsync(commentId, _userId, "next", false, CancellationToken.None);

        // Assert
        result.Forbidden.ShouldBeFalse();
        result.ErrorMessage.ShouldBe("Comment not found");
        result.Comment.ShouldBeNull();
    }
}
