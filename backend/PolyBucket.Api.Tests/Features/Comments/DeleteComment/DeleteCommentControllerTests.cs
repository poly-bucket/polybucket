using System;
using System.Threading;
using System.Threading.Tasks;
using Microsoft.AspNetCore.Mvc;
using Moq;
using PolyBucket.Api.Features.Comments.DeleteComment.Domain;
using PolyBucket.Api.Features.Comments.DeleteComment.Http;
using Shouldly;
using Xunit;

namespace PolyBucket.Api.Tests.Features.Comments.DeleteComment;

public class DeleteCommentControllerTests
{
    private readonly Mock<IDeleteCommentService> _service = new();
    private readonly Guid _userId = Guid.NewGuid();

    [Fact(DisplayName = "When deletion succeeds, the controller returns NoContent.")]
    public async Task DeleteComment_Success_ReturnsNoContent()
    {
        // Arrange
        _service.Setup(s => s.DeleteAsync(It.IsAny<Guid>(), _userId, false, It.IsAny<CancellationToken>())).ReturnsAsync(true);
        var controller = new DeleteCommentController(_service.Object).WithUser(_userId);

        // Act
        var result = await controller.DeleteComment(Guid.NewGuid(), CancellationToken.None);

        // Assert
        result.ShouldBeOfType<NoContentResult>();
    }

    [Fact(DisplayName = "When the caller has no user id claim, the controller returns Unauthorized.")]
    public async Task DeleteComment_NoUser_ReturnsUnauthorized()
    {
        // Arrange
        var controller = new DeleteCommentController(_service.Object).WithUser(null);

        // Act
        var result = await controller.DeleteComment(Guid.NewGuid(), CancellationToken.None);

        // Assert
        result.ShouldBeOfType<UnauthorizedResult>();
        _service.Verify(s => s.DeleteAsync(It.IsAny<Guid>(), It.IsAny<Guid>(), It.IsAny<bool>(), It.IsAny<CancellationToken>()), Times.Never);
    }

    [Fact(DisplayName = "When the comment cannot be deleted, the controller returns NotFound.")]
    public async Task DeleteComment_NotDeleted_ReturnsNotFound()
    {
        // Arrange
        _service.Setup(s => s.DeleteAsync(It.IsAny<Guid>(), _userId, false, It.IsAny<CancellationToken>())).ReturnsAsync(false);
        var controller = new DeleteCommentController(_service.Object).WithUser(_userId);

        // Act
        var result = await controller.DeleteComment(Guid.NewGuid(), CancellationToken.None);

        // Assert
        result.ShouldBeOfType<NotFoundResult>();
    }

    [Fact(DisplayName = "When an admin deletes a comment, the service is told the caller is an admin.")]
    public async Task DeleteComment_Admin_PassesAdminFlag()
    {
        // Arrange
        var commentId = Guid.NewGuid();
        _service.Setup(s => s.DeleteAsync(commentId, _userId, true, It.IsAny<CancellationToken>())).ReturnsAsync(true);
        var controller = new DeleteCommentController(_service.Object).WithUser(_userId, "Admin");

        // Act
        var result = await controller.DeleteComment(commentId, CancellationToken.None);

        // Assert
        result.ShouldBeOfType<NoContentResult>();
    }
}
