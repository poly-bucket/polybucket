using System;
using System.Threading;
using System.Threading.Tasks;
using Microsoft.AspNetCore.Mvc;
using Moq;
using PolyBucket.Api.Features.Comments.Plugins;
using PolyBucket.Api.Features.Comments.UpdateComment.Domain;
using PolyBucket.Api.Features.Comments.UpdateComment.Http;
using Shouldly;
using Xunit;

namespace PolyBucket.Api.Tests.Features.Comments.UpdateComment;

public class UpdateCommentControllerTests
{
    private readonly Mock<IUpdateCommentService> _service = new();
    private readonly Guid _userId = Guid.NewGuid();

    [Fact(DisplayName = "When the caller updates their comment, the updated comment is returned.")]
    public async Task UpdateComment_Valid_ReturnsOk()
    {
        // Arrange
        var commentId = Guid.NewGuid();
        var response = new CommentResponse { Id = commentId, Content = "updated" };
        _service.Setup(s => s.UpdateAsync(commentId, _userId, "updated", false, It.IsAny<CancellationToken>()))
            .ReturnsAsync(new UpdateCommentResult(response, null, false));
        var controller = new UpdateCommentController(_service.Object).WithUser(_userId);

        // Act
        var result = await controller.UpdateComment(commentId, new UpdateCommentContentRequest { Content = "updated" }, CancellationToken.None);

        // Assert
        result.ShouldBeOfType<OkObjectResult>();
    }

    [Fact(DisplayName = "When the caller has no user id claim, the controller returns Unauthorized.")]
    public async Task UpdateComment_NoUser_ReturnsUnauthorized()
    {
        // Arrange
        var controller = new UpdateCommentController(_service.Object).WithUser(null);

        // Act
        var result = await controller.UpdateComment(Guid.NewGuid(), new UpdateCommentContentRequest { Content = "x" }, CancellationToken.None);

        // Assert
        result.ShouldBeOfType<UnauthorizedResult>();
        _service.Verify(s => s.UpdateAsync(It.IsAny<Guid>(), It.IsAny<Guid>(), It.IsAny<string>(), It.IsAny<bool>(), It.IsAny<CancellationToken>()), Times.Never);
    }

    [Fact(DisplayName = "When the caller cannot edit the comment, the controller returns Forbid.")]
    public async Task UpdateComment_Forbidden_ReturnsForbid()
    {
        // Arrange
        _service.Setup(s => s.UpdateAsync(It.IsAny<Guid>(), _userId, "next", false, It.IsAny<CancellationToken>()))
            .ReturnsAsync(new UpdateCommentResult(null, null, true));
        var controller = new UpdateCommentController(_service.Object).WithUser(_userId);

        // Act
        var result = await controller.UpdateComment(Guid.NewGuid(), new UpdateCommentContentRequest { Content = "next" }, CancellationToken.None);

        // Assert
        result.ShouldBeOfType<ForbidResult>();
    }

    [Fact(DisplayName = "When the update is rejected, the controller returns BadRequest.")]
    public async Task UpdateComment_Error_ReturnsBadRequest()
    {
        // Arrange
        _service.Setup(s => s.UpdateAsync(It.IsAny<Guid>(), _userId, "next", false, It.IsAny<CancellationToken>()))
            .ReturnsAsync(new UpdateCommentResult(null, "Comment not found", false));
        var controller = new UpdateCommentController(_service.Object).WithUser(_userId);

        // Act
        var result = await controller.UpdateComment(Guid.NewGuid(), new UpdateCommentContentRequest { Content = "next" }, CancellationToken.None);

        // Assert
        result.ShouldBeOfType<BadRequestObjectResult>();
    }
}
