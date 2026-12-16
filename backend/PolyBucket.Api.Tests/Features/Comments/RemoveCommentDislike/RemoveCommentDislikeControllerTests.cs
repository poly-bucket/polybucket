using System;
using System.Threading;
using System.Threading.Tasks;
using Microsoft.AspNetCore.Mvc;
using Moq;
using PolyBucket.Api.Features.Comments.LikeComment.Domain;
using PolyBucket.Api.Features.Comments.RemoveCommentDislike.Domain;
using PolyBucket.Api.Features.Comments.RemoveCommentDislike.Http;
using Shouldly;
using Xunit;

namespace PolyBucket.Api.Tests.Features.Comments.RemoveCommentDislike;

public class RemoveCommentDislikeControllerTests
{
    private readonly Mock<IRemoveCommentDislikeService> _service = new();
    private readonly Guid _userId = Guid.NewGuid();

    [Fact(DisplayName = "When a dislike is removed, the controller returns Ok.")]
    public async Task RemoveDislike_ReturnsOk()
    {
        // Arrange
        _service.Setup(s => s.RemoveReactionAsync(It.IsAny<Guid>(), _userId, It.IsAny<CancellationToken>()))
            .ReturnsAsync(new CommentReactionOutcome(CommentReactionChange.Unchanged, 0, 1, null));
        var controller = new RemoveCommentDislikeController(_service.Object).WithUser(_userId);

        // Act
        var result = await controller.RemoveDislike(Guid.NewGuid(), CancellationToken.None);

        // Assert
        result.ShouldBeOfType<OkObjectResult>();
    }

    [Fact(DisplayName = "When the comment does not exist, the controller returns NotFound.")]
    public async Task RemoveDislike_Missing_ReturnsNotFound()
    {
        // Arrange
        _service.Setup(s => s.RemoveReactionAsync(It.IsAny<Guid>(), _userId, It.IsAny<CancellationToken>()))
            .ReturnsAsync(CommentReactionOutcome.NotFound);
        var controller = new RemoveCommentDislikeController(_service.Object).WithUser(_userId);

        // Act
        var result = await controller.RemoveDislike(Guid.NewGuid(), CancellationToken.None);

        // Assert
        result.ShouldBeOfType<NotFoundResult>();
    }

    [Fact(DisplayName = "When the caller removes a dislike from their own comment, the controller returns Forbid.")]
    public async Task RemoveDislike_Forbidden_ReturnsForbid()
    {
        // Arrange
        _service.Setup(s => s.RemoveReactionAsync(It.IsAny<Guid>(), _userId, It.IsAny<CancellationToken>()))
            .ReturnsAsync(CommentReactionOutcome.Forbidden);
        var controller = new RemoveCommentDislikeController(_service.Object).WithUser(_userId);

        // Act
        var result = await controller.RemoveDislike(Guid.NewGuid(), CancellationToken.None);

        // Assert
        result.ShouldBeOfType<ForbidResult>();
    }

    [Fact(DisplayName = "When the caller has no user id claim, the controller returns Unauthorized.")]
    public async Task RemoveDislike_NoUser_ReturnsUnauthorized()
    {
        // Arrange
        var controller = new RemoveCommentDislikeController(_service.Object).WithUser(null);

        // Act
        var result = await controller.RemoveDislike(Guid.NewGuid(), CancellationToken.None);

        // Assert
        result.ShouldBeOfType<UnauthorizedResult>();
        _service.Verify(s => s.RemoveReactionAsync(It.IsAny<Guid>(), It.IsAny<Guid>(), It.IsAny<CancellationToken>()), Times.Never);
    }
}
