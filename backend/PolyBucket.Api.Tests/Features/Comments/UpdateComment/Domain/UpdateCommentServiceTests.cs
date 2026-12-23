using System;
using System.Collections.Generic;
using System.Threading;
using System.Threading.Tasks;
using Moq;
using PolyBucket.Api.Features.Comments.Domain;
using PolyBucket.Api.Features.Comments.GetCommentsForTarget.Domain;
using PolyBucket.Api.Features.Comments.Plugins;
using PolyBucket.Api.Features.Comments.UpdateComment.Domain;
using PolyBucket.Api.Features.Comments.UpdateComment.Repository;
using PolyBucket.Database.Entities.Comments;
using Shouldly;
using Xunit;

namespace PolyBucket.Api.Tests.Features.Comments.UpdateComment.Domain;

public class UpdateCommentServiceTests
{
    private readonly Mock<IUpdateCommentRepository> _repository = new();
    private readonly Mock<ICommentResponseMapper> _mapper = new();
    private readonly Mock<ICommentPermissionEvaluator> _permissions = new();
    private readonly Mock<ICommentTargetAccessEvaluator> _targetAccess = new();
    private readonly Guid _userId = Guid.NewGuid();

    public UpdateCommentServiceTests()
    {
        _targetAccess.Setup(a => a.CanAccessCommentAsync(It.IsAny<Guid>(), It.IsAny<Guid?>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync(true);
        _permissions.Setup(p => p.CanDeleteAnyCommentAsync(It.IsAny<Guid?>(), It.IsAny<CancellationToken>())).ReturnsAsync(false);
    }

    private UpdateCommentService CreateService() =>
        new(_repository.Object, _mapper.Object, _permissions.Object, _targetAccess.Object);

    [Fact(DisplayName = "When the caller cannot edit the comment, the result is forbidden.")]
    public async Task UpdateAsync_Unauthorized_SetsForbidden()
    {
        // Arrange
        var commentId = Guid.NewGuid();
        _permissions.Setup(p => p.CanEditAnyCommentAsync(_userId, It.IsAny<CancellationToken>())).ReturnsAsync(false);
        _repository.Setup(r => r.UpdateCommentAsync(commentId, _userId, "next", false, It.IsAny<CancellationToken>()))
            .ThrowsAsync(new UnauthorizedAccessException("User cannot edit this comment"));
        var service = CreateService();

        // Act
        var result = await service.UpdateAsync(commentId, _userId, "next", CancellationToken.None);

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
        _permissions.Setup(p => p.CanEditAnyCommentAsync(_userId, It.IsAny<CancellationToken>())).ReturnsAsync(false);
        _repository.Setup(r => r.UpdateCommentAsync(commentId, _userId, "next", false, It.IsAny<CancellationToken>()))
            .ThrowsAsync(new InvalidOperationException("Comment not found"));
        var service = CreateService();

        // Act
        var result = await service.UpdateAsync(commentId, _userId, "next", CancellationToken.None);

        // Assert
        result.Forbidden.ShouldBeFalse();
        result.ErrorMessage.ShouldBe("Comment not found");
        result.Comment.ShouldBeNull();
    }

    [Fact(DisplayName = "When the caller has edit-any, the repository receives canEditAny true.")]
    public async Task UpdateAsync_EditAny_PassesFlagToRepository()
    {
        // Arrange
        var commentId = Guid.NewGuid();
        var entity = new EnhancedComment { Id = commentId, Content = "next" };
        _permissions.Setup(p => p.CanEditAnyCommentAsync(_userId, It.IsAny<CancellationToken>())).ReturnsAsync(true);
        _repository.Setup(r => r.UpdateCommentAsync(commentId, _userId, "next", true, It.IsAny<CancellationToken>())).ReturnsAsync(entity);
        _mapper.Setup(m => m.MapAsync(It.IsAny<IReadOnlyList<EnhancedComment>>(), _userId, false, true, true, It.IsAny<CancellationToken>()))
            .ReturnsAsync(new List<CommentResponse> { new() { Id = commentId, Content = "next" } });
        var service = CreateService();

        // Act
        var result = await service.UpdateAsync(commentId, _userId, "next", CancellationToken.None);

        // Assert
        result.Forbidden.ShouldBeFalse();
        result.Comment.ShouldNotBeNull();
        result.Comment!.Content.ShouldBe("next");
    }
}