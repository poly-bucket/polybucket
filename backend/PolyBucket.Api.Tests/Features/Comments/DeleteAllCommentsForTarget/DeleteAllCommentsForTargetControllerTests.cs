using System;
using System.Threading;
using System.Threading.Tasks;
using Microsoft.AspNetCore.Mvc;
using Moq;
using PolyBucket.Api.Features.Comments.DeleteAllCommentsForTarget.Domain;
using PolyBucket.Api.Features.Comments.DeleteAllCommentsForTarget.Http;
using Shouldly;
using Xunit;

namespace PolyBucket.Api.Tests.Features.Comments.DeleteAllCommentsForTarget;

public class DeleteAllCommentsForTargetControllerTests
{
    private readonly Mock<IDeleteAllCommentsForTargetService> _service = new();

    [Fact(DisplayName = "When deletion succeeds, the controller returns Ok.")]
    public async Task DeleteAllCommentsForTarget_Success_ReturnsOk()
    {
        // Arrange
        _service.Setup(s => s.DeleteAllAsync("model", It.IsAny<Guid>(), It.IsAny<Guid>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync(new DeleteAllCommentsForTargetResult(true, null));
        var controller = new DeleteAllCommentsForTargetController(_service.Object).WithUser(Guid.NewGuid(), "Admin");

        // Act
        var result = await controller.DeleteAllCommentsForTarget("model", Guid.NewGuid(), CancellationToken.None);

        // Assert
        result.ShouldBeOfType<OkObjectResult>();
    }

    [Fact(DisplayName = "When deletion is rejected, the controller returns BadRequest.")]
    public async Task DeleteAllCommentsForTarget_Error_ReturnsBadRequest()
    {
        // Arrange
        _service.Setup(s => s.DeleteAllAsync("printer", It.IsAny<Guid>(), It.IsAny<Guid>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync(new DeleteAllCommentsForTargetResult(false, "Invalid target type: printer"));
        var controller = new DeleteAllCommentsForTargetController(_service.Object).WithUser(Guid.NewGuid(), "Admin");

        // Act
        var result = await controller.DeleteAllCommentsForTarget("printer", Guid.NewGuid(), CancellationToken.None);

        // Assert
        result.ShouldBeOfType<BadRequestObjectResult>();
    }

    [Fact(DisplayName = "When the caller has no user id claim, the controller returns Unauthorized.")]
    public async Task DeleteAllCommentsForTarget_NoUser_ReturnsUnauthorized()
    {
        // Arrange
        var controller = new DeleteAllCommentsForTargetController(_service.Object).WithUser(null, "Admin");

        // Act
        var result = await controller.DeleteAllCommentsForTarget("model", Guid.NewGuid(), CancellationToken.None);

        // Assert
        result.ShouldBeOfType<UnauthorizedResult>();
        _service.Verify(s => s.DeleteAllAsync(It.IsAny<string>(), It.IsAny<Guid>(), It.IsAny<Guid>(), It.IsAny<CancellationToken>()), Times.Never);
    }
}
