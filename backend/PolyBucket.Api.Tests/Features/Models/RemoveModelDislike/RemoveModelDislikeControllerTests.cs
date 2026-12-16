using System;
using System.Threading;
using System.Threading.Tasks;
using Microsoft.AspNetCore.Mvc;
using Moq;
using PolyBucket.Api.Features.Models.LikeModel.Domain;
using PolyBucket.Api.Features.Models.LikeModel.Http;
using PolyBucket.Api.Features.Models.RemoveModelDislike.Domain;
using PolyBucket.Api.Features.Models.RemoveModelDislike.Http;
using PolyBucket.Api.Tests.Features.Comments;
using PolyBucket.Database.Entities.Models.Enums;
using Shouldly;
using Xunit;

namespace PolyBucket.Api.Tests.Features.Models.RemoveModelDislike;

public class RemoveModelDislikeControllerTests
{
    private readonly Mock<IRemoveModelDislikeService> _service = new();
    private readonly Guid _userId = Guid.NewGuid();

    [Fact(DisplayName = "When a dislike is removed, the controller returns Ok with the reaction counts.")]
    public async Task RemoveDislike_Applied_ReturnsOk()
    {
        // Arrange
        var modelId = Guid.NewGuid();
        _service.Setup(s => s.RemoveDislikeAsync(modelId, It.IsAny<System.Security.Claims.ClaimsPrincipal>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync(new ModelReactionOutcome(ModelReactionChange.Applied, 5, 0, null));
        var controller = new RemoveModelDislikeController(_service.Object).WithUser(_userId);

        // Act
        var result = await controller.RemoveDislike(modelId.ToString(), CancellationToken.None);

        // Assert
        var body = result.ShouldBeOfType<OkObjectResult>().Value.ShouldBeOfType<ModelReactionResponse>();
        body.Likes.ShouldBe(5);
        body.Dislikes.ShouldBe(0);
        body.Changed.ShouldBeTrue();
        body.UserHasDisliked.ShouldBeFalse();
    }

    [Fact(DisplayName = "When the dislike is already absent, the controller returns Ok and Changed is false.")]
    public async Task RemoveDislike_Unchanged_ReturnsOk()
    {
        // Arrange
        var modelId = Guid.NewGuid();
        _service.Setup(s => s.RemoveDislikeAsync(modelId, It.IsAny<System.Security.Claims.ClaimsPrincipal>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync(new ModelReactionOutcome(ModelReactionChange.Unchanged, 1, 2, ModelReactionType.Like));
        var controller = new RemoveModelDislikeController(_service.Object).WithUser(_userId);

        // Act
        var result = await controller.RemoveDislike(modelId.ToString(), CancellationToken.None);

        // Assert
        var body = result.ShouldBeOfType<OkObjectResult>().Value.ShouldBeOfType<ModelReactionResponse>();
        body.Likes.ShouldBe(1);
        body.Dislikes.ShouldBe(2);
        body.Changed.ShouldBeFalse();
        body.UserHasLiked.ShouldBeTrue();
    }

    [Fact(DisplayName = "When the model is missing, the remove dislike controller returns NotFound.")]
    public async Task RemoveDislike_Missing_ReturnsNotFound()
    {
        // Arrange
        _service.Setup(s => s.RemoveDislikeAsync(It.IsAny<Guid>(), It.IsAny<System.Security.Claims.ClaimsPrincipal>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync(ModelReactionOutcome.NotFound);
        var controller = new RemoveModelDislikeController(_service.Object).WithUser(_userId);

        // Act
        var result = await controller.RemoveDislike(Guid.NewGuid().ToString(), CancellationToken.None);

        // Assert
        result.ShouldBeOfType<NotFoundResult>();
    }

    [Fact(DisplayName = "When the author removes a dislike from their own model, the controller returns Forbid.")]
    public async Task RemoveDislike_Author_ReturnsForbid()
    {
        // Arrange
        _service.Setup(s => s.RemoveDislikeAsync(It.IsAny<Guid>(), It.IsAny<System.Security.Claims.ClaimsPrincipal>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync(ModelReactionOutcome.Forbidden);
        var controller = new RemoveModelDislikeController(_service.Object).WithUser(_userId);

        // Act
        var result = await controller.RemoveDislike(Guid.NewGuid().ToString(), CancellationToken.None);

        // Assert
        result.ShouldBeOfType<ForbidResult>();
    }
}
