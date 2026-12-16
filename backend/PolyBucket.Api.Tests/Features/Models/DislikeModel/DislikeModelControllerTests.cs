using System;
using System.Threading;
using System.Threading.Tasks;
using Microsoft.AspNetCore.Mvc;
using Moq;
using PolyBucket.Api.Features.Models.DislikeModel.Http;
using PolyBucket.Api.Features.Models.DislikeModel.Domain;
using PolyBucket.Api.Features.Models.LikeModel.Http;
using PolyBucket.Api.Features.Models.LikeModel.Domain;
using PolyBucket.Database.Entities.Models.Enums;
using PolyBucket.Api.Tests.Features.Comments;
using Shouldly;
using Xunit;

namespace PolyBucket.Api.Tests.Features.Models.DislikeModel;

public class DislikeModelControllerTests
{
    private readonly Mock<IDislikeModelService> _service = new();
    private readonly Guid _userId = Guid.NewGuid();

    [Fact(DisplayName = "When disliking a model, the controller returns Ok with dislike counts.")]
    public async Task DislikeModel_ReturnsOkWithBody()
    {
        var modelId = Guid.NewGuid();
        _service.Setup(s => s.DislikeAsync(modelId, It.IsAny<System.Security.Claims.ClaimsPrincipal>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync(new ModelReactionOutcome(ModelReactionChange.Applied, 0, 1, ModelReactionType.Dislike));
        var controller = new DislikeModelController(_service.Object).WithUser(_userId);

        var result = await controller.DislikeModel(modelId.ToString(), CancellationToken.None);

        var body = result.ShouldBeOfType<OkObjectResult>().Value.ShouldBeOfType<ModelReactionResponse>();
        body.Dislikes.ShouldBe(1);
        body.UserHasDisliked.ShouldBeTrue();
    }

    [Fact(DisplayName = "When the model is missing, the controller returns NotFound.")]
    public async Task DislikeModel_Missing_ReturnsNotFound()
    {
        _service.Setup(s => s.DislikeAsync(It.IsAny<Guid>(), It.IsAny<System.Security.Claims.ClaimsPrincipal>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync(ModelReactionOutcome.NotFound);
        var controller = new DislikeModelController(_service.Object).WithUser(_userId);

        var result = await controller.DislikeModel(Guid.NewGuid().ToString(), CancellationToken.None);

        result.ShouldBeOfType<NotFoundResult>();
    }

    [Fact(DisplayName = "When the author dislikes their own model, the controller returns Forbid.")]
    public async Task DislikeModel_Author_ReturnsForbid()
    {
        // Arrange
        _service.Setup(s => s.DislikeAsync(It.IsAny<Guid>(), It.IsAny<System.Security.Claims.ClaimsPrincipal>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync(ModelReactionOutcome.Forbidden);
        var controller = new DislikeModelController(_service.Object).WithUser(_userId);

        // Act
        var result = await controller.DislikeModel(Guid.NewGuid().ToString(), CancellationToken.None);

        // Assert
        result.ShouldBeOfType<ForbidResult>();
    }

    [Fact(DisplayName = "When the dislike is already present, the controller returns Ok and Changed is false.")]
    public async Task DislikeModel_Unchanged_ReturnsOk()
    {
        // Arrange
        var modelId = Guid.NewGuid();
        _service.Setup(s => s.DislikeAsync(modelId, It.IsAny<System.Security.Claims.ClaimsPrincipal>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync(new ModelReactionOutcome(ModelReactionChange.Unchanged, 1, 6, ModelReactionType.Dislike));
        var controller = new DislikeModelController(_service.Object).WithUser(_userId);

        // Act
        var result = await controller.DislikeModel(modelId.ToString(), CancellationToken.None);

        // Assert
        var body = result.ShouldBeOfType<OkObjectResult>().Value.ShouldBeOfType<ModelReactionResponse>();
        body.Likes.ShouldBe(1);
        body.Dislikes.ShouldBe(6);
        body.Changed.ShouldBeFalse();
        body.UserHasDisliked.ShouldBeTrue();
    }

    [Fact(DisplayName = "When reactions are disabled, the dislike controller returns Forbid.")]
    public async Task DislikeModel_Disabled_ReturnsForbid()
    {
        // Arrange
        _service.Setup(s => s.DislikeAsync(It.IsAny<Guid>(), It.IsAny<System.Security.Claims.ClaimsPrincipal>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync(ModelReactionOutcome.Disabled);
        var controller = new DislikeModelController(_service.Object).WithUser(_userId);

        // Act
        var result = await controller.DislikeModel(Guid.NewGuid().ToString(), CancellationToken.None);

        // Assert
        result.ShouldBeOfType<ForbidResult>();
    }

    [Fact(DisplayName = "When the caller cannot access the model, the dislike controller returns Unauthorized.")]
    public async Task DislikeModel_Unauthorized_ReturnsUnauthorized()
    {
        // Arrange
        _service.Setup(s => s.DislikeAsync(It.IsAny<Guid>(), It.IsAny<System.Security.Claims.ClaimsPrincipal>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync(ModelReactionOutcome.Unauthorized);
        var controller = new DislikeModelController(_service.Object).WithUser(_userId);

        // Act
        var result = await controller.DislikeModel(Guid.NewGuid().ToString(), CancellationToken.None);

        // Assert
        result.ShouldBeOfType<UnauthorizedResult>();
    }
}
