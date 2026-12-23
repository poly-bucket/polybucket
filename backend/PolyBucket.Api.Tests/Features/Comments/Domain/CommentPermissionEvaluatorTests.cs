using System;
using System.Threading;
using System.Threading.Tasks;
using Moq;
using PolyBucket.Api.Features.ACL.Domain;
using PolyBucket.Api.Features.ACL.Services;
using PolyBucket.Api.Features.Comments.Domain;
using Shouldly;
using Xunit;

namespace PolyBucket.Api.Tests.Features.Comments.Domain;

public class CommentPermissionEvaluatorTests
{
    private readonly Mock<IPermissionService> _permissions = new();

    [Fact(DisplayName = "When the user id is null, CanModerateComments returns false.")]
    public async Task CanModerateComments_NullUser_ReturnsFalse()
    {
        // Arrange
        var evaluator = new CommentPermissionEvaluator(_permissions.Object);

        // Act
        var granted = await evaluator.CanModerateCommentsAsync(null, CancellationToken.None);

        // Assert
        granted.ShouldBeFalse();
        _permissions.Verify(p => p.HasPermissionAsync(It.IsAny<Guid>(), It.IsAny<string>()), Times.Never);
    }

    [Fact(DisplayName = "When the user has moderation permission, CanModerateComments returns true.")]
    public async Task CanModerateComments_WithPermission_ReturnsTrue()
    {
        // Arrange
        var userId = Guid.NewGuid();
        _permissions.Setup(p => p.HasPermissionAsync(userId, PermissionConstants.MODERATION_MODERATE_COMMENTS)).ReturnsAsync(true);
        var evaluator = new CommentPermissionEvaluator(_permissions.Object);

        // Act
        var granted = await evaluator.CanModerateCommentsAsync(userId, CancellationToken.None);

        // Assert
        granted.ShouldBeTrue();
    }

    [Fact(DisplayName = "When the user lacks edit-any permission, CanEditAnyComment returns false.")]
    public async Task CanEditAnyComment_WithoutPermission_ReturnsFalse()
    {
        // Arrange
        var userId = Guid.NewGuid();
        _permissions.Setup(p => p.HasPermissionAsync(userId, PermissionConstants.COMMENT_EDIT_ANY)).ReturnsAsync(false);
        var evaluator = new CommentPermissionEvaluator(_permissions.Object);

        // Act
        var granted = await evaluator.CanEditAnyCommentAsync(userId, CancellationToken.None);

        // Assert
        granted.ShouldBeFalse();
    }

    [Fact(DisplayName = "When the user has comment delete-any permission, CanDeleteAnyComment returns true.")]
    public async Task CanDeleteAnyComment_WithPermission_ReturnsTrue()
    {
        // Arrange
        var userId = Guid.NewGuid();
        _permissions.Setup(p => p.HasPermissionAsync(userId, PermissionConstants.COMMENT_DELETE_ANY)).ReturnsAsync(true);
        var evaluator = new CommentPermissionEvaluator(_permissions.Object);

        // Act
        var granted = await evaluator.CanDeleteAnyCommentAsync(userId, CancellationToken.None);

        // Assert
        granted.ShouldBeTrue();
    }
}