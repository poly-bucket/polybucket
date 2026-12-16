using System;
using System.Threading;
using System.Threading.Tasks;
using Microsoft.AspNetCore.Mvc;
using Moq;
using PolyBucket.Api.Features.Comments.Http;
using PolyBucket.Api.Features.Comments.LikeComment.Domain;
using PolyBucket.Api.Features.Comments.RemoveCommentLike.Domain;
using PolyBucket.Api.Features.Comments.RemoveCommentLike.Http;
using Shouldly;
using Xunit;

namespace PolyBucket.Api.Tests.Features.Comments.RemoveCommentLike;

public class RemoveCommentLikeControllerTests
{
    private readonly Mock<IRemoveCommentLikeService> _service = new();
    private readonly Guid _userId = Guid.NewGuid();

    [Fact(DisplayName = "When a like is removed, the controller returns Ok.")]
    public async Task RemoveLike_ReturnsOk()
    {
        // Arrange
        _service.Setup(s => s.RemoveReactionAsync(It.IsAny<Guid>(), _userId, It.IsAny<CancellationToken>()))
            .ReturnsAsync(new CommentReactionOutcome(CommentReactionChange.Unchanged, 1, 0, null));
        var controller = new RemoveCommentLikeController(_service.Object).WithUser(_userId);

        // Act
        var result = await controller.RemoveLike(Guid.NewGuid(), CancellationToken.None);

        // Assert
        result.ShouldBeOfType<OkObjectResult>();
    }

    [Fact(DisplayName = "When the comment does not exist, the controller returns NotFound.")]
    public async Task RemoveLike_Missing_ReturnsNotFound()
    {
        // Arrange
        _service.Setup(s => s.RemoveReactionAsync(It.IsAny<Guid>(), _userId, It.IsAny<CancellationToken>()))
            .ReturnsAsync(CommentReactionOutcome.NotFound);
        var controller = new RemoveCommentLikeController(_service.Object).WithUser(_userId);

        // Act
        var result = await controller.RemoveLike(Guid.NewGuid(), CancellationToken.None);

        // Assert
        result.ShouldBeOfType<NotFoundResult>();
    }

    [Fact(DisplayName = "When the caller removes a like from their own comment, the controller returns Forbid.")]
    public async Task RemoveLike_Forbidden_ReturnsForbid()
    {
        // Arrange
        _service.Setup(s => s.RemoveReactionAsync(It.IsAny<Guid>(), _userId, It.IsAny<CancellationToken>()))
            .ReturnsAsync(CommentReactionOutcome.Forbidden);
        var controller = new RemoveCommentLikeController(_service.Object).WithUser(_userId);

        // Act
        var result = await controller.RemoveLike(Guid.NewGuid(), CancellationToken.None);

        // Assert
        result.ShouldBeOfType<ForbidResult>();
    }

    [Fact(DisplayName = "When the caller has no user id claim, the controller returns Unauthorized.")]
    public async Task RemoveLike_NoUser_ReturnsUnauthorized()
    {
        // Arrange
        var controller = new RemoveCommentLikeController(_service.Object).WithUser(null);

        // Act
        var result = await controller.RemoveLike(Guid.NewGuid(), CancellationToken.None);

        // Assert
        result.ShouldBeOfType<UnauthorizedResult>();
        _service.Verify(s => s.RemoveReactionAsync(It.IsAny<Guid>(), It.IsAny<Guid>(), It.IsAny<CancellationToken>()), Times.Never);
    }
}
