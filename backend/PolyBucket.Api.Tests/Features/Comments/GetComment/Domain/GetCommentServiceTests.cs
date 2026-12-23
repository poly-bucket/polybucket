using System;
using System.Collections.Generic;
using System.Threading;
using System.Threading.Tasks;
using Moq;
using PolyBucket.Api.Features.Comments.Domain;
using PolyBucket.Api.Features.Comments.GetComment.Domain;
using PolyBucket.Api.Features.Comments.GetComment.Repository;
using PolyBucket.Api.Features.Comments.GetCommentsForTarget.Domain;
using PolyBucket.Api.Features.Comments.Plugins;
using PolyBucket.Database.Entities.Comments;
using Shouldly;
using Xunit;

namespace PolyBucket.Api.Tests.Features.Comments.GetComment.Domain;

public class GetCommentServiceTests
{
    private readonly Mock<IGetCommentRepository> _repository = new();
    private readonly Mock<ICommentResponseMapper> _mapper = new();
    private readonly Mock<ICommentPermissionEvaluator> _permissions = new();
    private readonly Mock<ICommentTargetAccessEvaluator> _targetAccess = new();
    private readonly Guid _userId = Guid.NewGuid();

    public GetCommentServiceTests()
    {
        _targetAccess.Setup(a => a.CanAccessCommentAsync(It.IsAny<Guid>(), It.IsAny<Guid?>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync(true);
    }

    private GetCommentService CreateService() =>
        new(_repository.Object, _mapper.Object, _permissions.Object, _targetAccess.Object);

    [Fact(DisplayName = "When the comment is missing, the result is not found.")]
    public async Task GetAsync_Missing_ReturnsNotFound()
    {
        // Arrange
        var commentId = Guid.NewGuid();
        _repository.Setup(r => r.GetCommentByIdAsync(commentId, It.IsAny<CancellationToken>())).ReturnsAsync((EnhancedComment?)null);
        var service = CreateService();

        // Act
        var result = await service.GetAsync(commentId, _userId, false, CancellationToken.None);

        // Assert
        result.NotFound.ShouldBeTrue();
        result.Comment.ShouldBeNull();
    }

    [Fact(DisplayName = "When the comment is hidden and the caller cannot moderate comments, the result is not found.")]
    public async Task GetAsync_HiddenUser_ReturnsNotFound()
    {
        // Arrange
        var commentId = Guid.NewGuid();
        _repository.Setup(r => r.GetCommentByIdAsync(commentId, It.IsAny<CancellationToken>()))
            .ReturnsAsync(new EnhancedComment { Id = commentId, IsHidden = true });
        _permissions.Setup(p => p.CanModerateCommentsAsync(_userId, It.IsAny<CancellationToken>())).ReturnsAsync(false);
        var service = CreateService();

        // Act
        var result = await service.GetAsync(commentId, _userId, false, CancellationToken.None);

        // Assert
        result.NotFound.ShouldBeTrue();
        _mapper.Verify(m => m.MapAsync(It.IsAny<IReadOnlyList<EnhancedComment>>(), It.IsAny<Guid?>(), It.IsAny<bool>(), It.IsAny<bool>(), It.IsAny<bool>(), It.IsAny<CancellationToken>()), Times.Never);
    }

    [Fact(DisplayName = "When the comment is hidden and the caller can moderate comments, the comment is returned.")]
    public async Task GetAsync_HiddenModerator_ReturnsComment()
    {
        // Arrange
        var commentId = Guid.NewGuid();
        var comment = new EnhancedComment { Id = commentId, IsHidden = true };
        _repository.Setup(r => r.GetCommentByIdAsync(commentId, It.IsAny<CancellationToken>())).ReturnsAsync(comment);
        _permissions.Setup(p => p.CanModerateCommentsAsync(_userId, It.IsAny<CancellationToken>())).ReturnsAsync(true);
        _permissions.Setup(p => p.CanEditAnyCommentAsync(_userId, It.IsAny<CancellationToken>())).ReturnsAsync(false);
        _mapper.Setup(m => m.MapAsync(It.IsAny<IReadOnlyList<EnhancedComment>>(), _userId, false, false, true, It.IsAny<CancellationToken>()))
            .ReturnsAsync(new List<CommentResponse> { new() { Id = commentId } });
        var service = CreateService();

        // Act
        var result = await service.GetAsync(commentId, _userId, false, CancellationToken.None);

        // Assert
        result.NotFound.ShouldBeFalse();
        result.Comment.ShouldNotBeNull();
        result.Comment!.Id.ShouldBe(commentId);
    }
}