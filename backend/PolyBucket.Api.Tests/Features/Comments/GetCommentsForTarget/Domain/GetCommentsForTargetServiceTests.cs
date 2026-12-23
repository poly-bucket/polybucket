using System;
using System.Collections.Generic;
using System.Threading;
using System.Threading.Tasks;
using Moq;
using PolyBucket.Api.Features.Comments.Domain;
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
    private readonly Mock<ICommentPermissionEvaluator> _permissions = new();
    private readonly Mock<ICommentTargetAccessEvaluator> _targetAccess = new();

    public GetCommentsForTargetServiceTests()
    {
        _targetAccess.Setup(a => a.CanAccessTargetAsync(It.IsAny<CommentTarget>(), It.IsAny<Guid?>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync(true);
        _repository.Setup(r => r.GetCommentsForTargetAsync(It.IsAny<CommentTarget>(), It.IsAny<bool>(), It.IsAny<int>(), It.IsAny<int>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync(new List<EnhancedComment>());
        _repository.Setup(r => r.GetCommentCountForTargetAsync(It.IsAny<CommentTarget>(), It.IsAny<bool>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync(0);
        _repository.Setup(r => r.GetCommentStatisticsAsync(It.IsAny<CommentTarget>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync(new CommentStatistics());
        _mapper.Setup(m => m.MapAsync(It.IsAny<IReadOnlyList<EnhancedComment>>(), It.IsAny<Guid?>(), It.IsAny<bool>(), It.IsAny<bool>(), true, It.IsAny<CancellationToken>()))
            .ReturnsAsync(new List<CommentResponse>());
        _permissions.Setup(p => p.CanEditAnyCommentAsync(It.IsAny<Guid?>(), It.IsAny<CancellationToken>())).ReturnsAsync(false);
        _permissions.Setup(p => p.CanDeleteAnyCommentAsync(It.IsAny<Guid?>(), It.IsAny<CancellationToken>())).ReturnsAsync(false);
    }

    private GetCommentsForTargetService CreateService() =>
        new(_repository.Object, _mapper.Object, _permissions.Object, _targetAccess.Object);

    [Fact(DisplayName = "When the target type is unknown, the repository is not called.")]
    public async Task GetAsync_InvalidType_ReturnsError()
    {
        // Arrange
        var service = CreateService();

        // Act
        var result = await service.GetAsync("printer", Guid.NewGuid(), 1, 20, false, null, CancellationToken.None);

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
        var service = CreateService();

        // Act
        var result = await service.GetAsync("model", Guid.NewGuid(), page, pageSize, false, null, CancellationToken.None);

        // Assert
        result.Page.ShouldBeNull();
        result.ErrorMessage.ShouldNotBeNull();
        result.ErrorMessage.ShouldContain("Page must be at least 1");
        _repository.Verify(r => r.GetCommentsForTargetAsync(It.IsAny<CommentTarget>(), It.IsAny<bool>(), It.IsAny<int>(), It.IsAny<int>(), It.IsAny<CancellationToken>()), Times.Never);
    }

    [Fact(DisplayName = "When a user asks for hidden comments, hidden comments stay excluded until moderation permission is granted.")]
    public async Task GetAsync_IncludeHidden_RequiresModerationPermission()
    {
        // Arrange
        var service = CreateService();
        var targetId = Guid.NewGuid();
        _permissions.Setup(p => p.CanModerateCommentsAsync(It.IsAny<Guid?>(), It.IsAny<CancellationToken>())).ReturnsAsync(false);
        await service.GetAsync("model", targetId, 1, 20, true, Guid.NewGuid(), CancellationToken.None);

        _permissions.Setup(p => p.CanModerateCommentsAsync(It.IsAny<Guid?>(), It.IsAny<CancellationToken>())).ReturnsAsync(true);

        // Act
        await service.GetAsync("model", targetId, 1, 20, true, Guid.NewGuid(), CancellationToken.None);

        // Assert
        _repository.Verify(r => r.GetCommentsForTargetAsync(It.IsAny<CommentTarget>(), false, 1, 20, It.IsAny<CancellationToken>()), Times.Once);
        _repository.Verify(r => r.GetCommentsForTargetAsync(It.IsAny<CommentTarget>(), true, 1, 20, It.IsAny<CancellationToken>()), Times.Once);
    }

    [Fact(DisplayName = "When the caller cannot view the target, the repository is not called.")]
    public async Task GetAsync_InaccessibleTarget_ReturnsNotFound()
    {
        // Arrange
        _targetAccess.Setup(a => a.CanAccessTargetAsync(It.IsAny<CommentTarget>(), It.IsAny<Guid?>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync(false);
        var service = CreateService();

        // Act
        var result = await service.GetAsync("model", Guid.NewGuid(), 1, 20, false, Guid.NewGuid(), CancellationToken.None);

        // Assert
        result.NotFound.ShouldBeTrue();
        result.Page.ShouldBeNull();
        _repository.Verify(r => r.GetCommentsForTargetAsync(It.IsAny<CommentTarget>(), It.IsAny<bool>(), It.IsAny<int>(), It.IsAny<int>(), It.IsAny<CancellationToken>()), Times.Never);
    }
}