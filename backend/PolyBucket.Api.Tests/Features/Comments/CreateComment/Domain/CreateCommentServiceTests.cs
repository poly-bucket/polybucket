using System;
using System.Collections.Generic;
using System.Threading;
using System.Threading.Tasks;
using Moq;
using PolyBucket.Api.Features.Comments.CreateComment.Domain;
using PolyBucket.Api.Features.Comments.CreateComment.Repository;
using PolyBucket.Api.Features.Comments.Domain;
using PolyBucket.Api.Features.Comments.GetCommentsForTarget.Domain;
using PolyBucket.Api.Features.Comments.Plugins;
using PolyBucket.Database.Entities.Comments;
using Shouldly;
using Xunit;

namespace PolyBucket.Api.Tests.Features.Comments.CreateComment.Domain;

public class CreateCommentServiceTests
{
    private readonly Mock<ICreateCommentRepository> _repository = new();
    private readonly Mock<ICommentResponseMapper> _mapper = new();
    private readonly Mock<ICommentPermissionEvaluator> _permissions = new();
    private readonly Mock<ICommentTargetAccessEvaluator> _targetAccess = new();
    private readonly Guid _userId = Guid.NewGuid();

    public CreateCommentServiceTests()
    {
        _targetAccess.Setup(a => a.CanAccessTargetAsync(It.IsAny<CommentTarget>(), It.IsAny<Guid?>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync(true);
        _permissions.Setup(p => p.CanEditAnyCommentAsync(It.IsAny<Guid?>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync(false);
        _permissions.Setup(p => p.CanDeleteAnyCommentAsync(It.IsAny<Guid?>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync(false);
    }

    private CreateCommentService CreateService() =>
        new(_repository.Object, _mapper.Object, _permissions.Object, _targetAccess.Object);

    [Fact(DisplayName = "When the repository throws InvalidOperationException, no comment is returned.")]
    public async Task CreateAsync_InvalidOperation_ReturnsError()
    {
        // Arrange
        var target = new CommentTarget { TargetId = Guid.NewGuid(), TargetType = CommentTargetType.Model };
        _repository.Setup(r => r.AddCommentAsync(target, _userId, "hello", null, It.IsAny<CancellationToken>()))
            .ThrowsAsync(new InvalidOperationException("Target missing"));
        var service = CreateService();

        // Act
        var result = await service.CreateAsync(_userId, target, "hello", null, CancellationToken.None);

        // Assert
        result.Comment.ShouldBeNull();
        result.ErrorMessage.ShouldBe("Target missing");
        _mapper.Verify(m => m.MapAsync(It.IsAny<IReadOnlyList<EnhancedComment>>(), It.IsAny<Guid?>(), It.IsAny<bool>(), It.IsAny<bool>(), It.IsAny<bool>(), It.IsAny<CancellationToken>()), Times.Never);
    }

    [Fact(DisplayName = "When a comment is created, the mapped response is returned.")]
    public async Task CreateAsync_Valid_ReturnsMappedComment()
    {
        // Arrange
        var target = new CommentTarget { TargetId = Guid.NewGuid(), TargetType = CommentTargetType.Model };
        var entity = new EnhancedComment { Id = Guid.NewGuid(), Content = "hello" };
        _repository.Setup(r => r.AddCommentAsync(target, _userId, "hello", null, It.IsAny<CancellationToken>())).ReturnsAsync(entity);
        _permissions.Setup(p => p.CanEditAnyCommentAsync(_userId, It.IsAny<CancellationToken>())).ReturnsAsync(false);
        _mapper.Setup(m => m.MapAsync(It.IsAny<IReadOnlyList<EnhancedComment>>(), _userId, false, false, false, It.IsAny<CancellationToken>()))
            .ReturnsAsync(new List<CommentResponse> { new() { Id = entity.Id } });
        var service = CreateService();

        // Act
        var result = await service.CreateAsync(_userId, target, "hello", null, CancellationToken.None);

        // Assert
        result.ErrorMessage.ShouldBeNull();
        result.Comment.ShouldNotBeNull();
        result.Comment!.Id.ShouldBe(entity.Id);
    }

    [Fact(DisplayName = "When the caller cannot view the target, no comment is created.")]
    public async Task CreateAsync_InaccessibleTarget_ReturnsNotFound()
    {
        // Arrange
        _targetAccess.Setup(a => a.CanAccessTargetAsync(It.IsAny<CommentTarget>(), _userId, It.IsAny<CancellationToken>()))
            .ReturnsAsync(false);
        var service = CreateService();
        var target = new CommentTarget { TargetId = Guid.NewGuid(), TargetType = CommentTargetType.Model };

        // Act
        var result = await service.CreateAsync(_userId, target, "hello", null, CancellationToken.None);

        // Assert
        result.NotFound.ShouldBeTrue();
        _repository.Verify(r => r.AddCommentAsync(It.IsAny<CommentTarget>(), It.IsAny<Guid>(), It.IsAny<string>(), It.IsAny<Guid?>(), It.IsAny<CancellationToken>()), Times.Never);
    }
}