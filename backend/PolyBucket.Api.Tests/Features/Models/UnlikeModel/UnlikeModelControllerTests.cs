using System;
using System.Threading;
using System.Threading.Tasks;
using Microsoft.AspNetCore.Mvc;
using Moq;
using PolyBucket.Api.Features.Models.LikeModel.Domain;
using PolyBucket.Api.Features.Models.LikeModel.Http;
using PolyBucket.Api.Features.Models.UnlikeModel.Domain;
using PolyBucket.Api.Features.Models.UnlikeModel.Http;
using PolyBucket.Api.Tests.Features.Comments;
using PolyBucket.Database.Entities.Models.Enums;
using Shouldly;
using Xunit;

namespace PolyBucket.Api.Tests.Features.Models.UnlikeModel;

public class UnlikeModelControllerTests
{
    private readonly Mock<IUnlikeModelService> _service = new();
    private readonly Guid _userId = Guid.NewGuid();

    [Fact(DisplayName = "When a like is removed, the controller returns Ok with the reaction counts.")]
    public async Task Unlike_Applied_ReturnsOk()
    {
        // Arrange
        var modelId = Guid.NewGuid();
        _service.Setup(s => s.UnlikeAsync(modelId, It.IsAny<System.Security.Claims.ClaimsPrincipal>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync(new ModelReactionOutcome(ModelReactionChange.Applied, 2, 1, null));
        var controller = new UnlikeModelController(_service.Object).WithUser(_userId);

        // Act
        var result = await controller.UnlikeModel(modelId.ToString(), CancellationToken.None);

        // Assert
        var body = result.ShouldBeOfType<OkObjectResult>().Value.ShouldBeOfType<ModelReactionResponse>();
        body.Likes.ShouldBe(2);
        body.Dislikes.ShouldBe(1);
        body.Changed.ShouldBeTrue();
        body.UserHasLiked.ShouldBeFalse();
    }

    [Fact(DisplayName = "When the like is already absent, the controller returns Ok and Changed is false.")]
    public async Task Unlike_Unchanged_ReturnsOk()
    {
        // Arrange
        var modelId = Guid.NewGuid();
        _service.Setup(s => s.UnlikeAsync(modelId, It.IsAny<System.Security.Claims.ClaimsPrincipal>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync(new ModelReactionOutcome(ModelReactionChange.Unchanged, 3, 4, ModelReactionType.Dislike));
        var controller = new UnlikeModelController(_service.Object).WithUser(_userId);

        // Act
        var result = await controller.UnlikeModel(modelId.ToString(), CancellationToken.None);

        // Assert
        var body = result.ShouldBeOfType<OkObjectResult>().Value.ShouldBeOfType<ModelReactionResponse>();
        body.Likes.ShouldBe(3);
        body.Dislikes.ShouldBe(4);
        body.Changed.ShouldBeFalse();
        body.UserHasDisliked.ShouldBeTrue();
    }

    [Fact(DisplayName = "When the model is missing, the unlike controller returns NotFound.")]
    public async Task Unlike_Missing_ReturnsNotFound()
    {
        // Arrange
        _service.Setup(s => s.UnlikeAsync(It.IsAny<Guid>(), It.IsAny<System.Security.Claims.ClaimsPrincipal>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync(ModelReactionOutcome.NotFound);
        var controller = new UnlikeModelController(_service.Object).WithUser(_userId);

        // Act
        var result = await controller.UnlikeModel(Guid.NewGuid().ToString(), CancellationToken.None);

        // Assert
        result.ShouldBeOfType<NotFoundResult>();
    }

    [Fact(DisplayName = "When the author unlikes their own model, the controller returns Forbid.")]
    public async Task Unlike_Author_ReturnsForbid()
    {
        // Arrange
        _service.Setup(s => s.UnlikeAsync(It.IsAny<Guid>(), It.IsAny<System.Security.Claims.ClaimsPrincipal>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync(ModelReactionOutcome.Forbidden);
        var controller = new UnlikeModelController(_service.Object).WithUser(_userId);

        // Act
        var result = await controller.UnlikeModel(Guid.NewGuid().ToString(), CancellationToken.None);

        // Assert
        result.ShouldBeOfType<ForbidResult>();
    }
}
