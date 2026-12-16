using System;
using System.Threading;
using System.Threading.Tasks;
using Microsoft.AspNetCore.Mvc;
using Moq;
using PolyBucket.Api.Features.Models.LikeModel.Http;
using PolyBucket.Api.Features.Models.LikeModel.Domain;
using PolyBucket.Database.Entities.Models.Enums;
using PolyBucket.Api.Tests.Features.Comments;
using Shouldly;
using Xunit;

namespace PolyBucket.Api.Tests.Features.Models.LikeModel;

public class LikeModelControllerTests
{
    private readonly Mock<ILikeModelService> _service = new();
    private readonly Guid _userId = Guid.NewGuid();

    [Fact(DisplayName = "When liking a model, the controller returns Ok with reaction counts.")]
    public async Task LikeModel_ReturnsOkWithBody()
    {
        var modelId = Guid.NewGuid();
        _service.Setup(s => s.LikeAsync(modelId, It.IsAny<System.Security.Claims.ClaimsPrincipal>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync(new ModelReactionOutcome(ModelReactionChange.Applied, 1, 0, ModelReactionType.Like));
        var controller = new LikeModelController(_service.Object).WithUser(_userId);

        var result = await controller.LikeModel(modelId.ToString(), CancellationToken.None);

        var body = result.ShouldBeOfType<OkObjectResult>().Value.ShouldBeOfType<ModelReactionResponse>();
        body.Likes.ShouldBe(1);
        body.UserHasLiked.ShouldBeTrue();
    }

    [Fact(DisplayName = "When the author likes their own model, the controller returns Forbid.")]
    public async Task LikeModel_SelfReaction_ReturnsForbid()
    {
        var modelId = Guid.NewGuid();
        _service.Setup(s => s.LikeAsync(modelId, It.IsAny<System.Security.Claims.ClaimsPrincipal>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync(ModelReactionOutcome.Forbidden);
        var controller = new LikeModelController(_service.Object).WithUser(_userId);

        var result = await controller.LikeModel(modelId.ToString(), CancellationToken.None);

        result.ShouldBeOfType<ForbidResult>();
    }

    [Fact(DisplayName = "When the model is missing, the like controller returns NotFound.")]
    public async Task LikeModel_Missing_ReturnsNotFound()
    {
        // Arrange
        _service.Setup(s => s.LikeAsync(It.IsAny<Guid>(), It.IsAny<System.Security.Claims.ClaimsPrincipal>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync(ModelReactionOutcome.NotFound);
        var controller = new LikeModelController(_service.Object).WithUser(_userId);

        // Act
        var result = await controller.LikeModel(Guid.NewGuid().ToString(), CancellationToken.None);

        // Assert
        result.ShouldBeOfType<NotFoundResult>();
    }

    [Fact(DisplayName = "When the like is already present, the controller returns Ok and Changed is false.")]
    public async Task LikeModel_Unchanged_ReturnsOk()
    {
        // Arrange
        var modelId = Guid.NewGuid();
        _service.Setup(s => s.LikeAsync(modelId, It.IsAny<System.Security.Claims.ClaimsPrincipal>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync(new ModelReactionOutcome(ModelReactionChange.Unchanged, 4, 2, ModelReactionType.Like));
        var controller = new LikeModelController(_service.Object).WithUser(_userId);

        // Act
        var result = await controller.LikeModel(modelId.ToString(), CancellationToken.None);

        // Assert
        var body = result.ShouldBeOfType<OkObjectResult>().Value.ShouldBeOfType<ModelReactionResponse>();
        body.Likes.ShouldBe(4);
        body.Dislikes.ShouldBe(2);
        body.Changed.ShouldBeFalse();
        body.UserHasLiked.ShouldBeTrue();
    }

    [Fact(DisplayName = "When reactions are disabled, the like controller returns Forbid.")]
    public async Task LikeModel_Disabled_ReturnsForbid()
    {
        // Arrange
        _service.Setup(s => s.LikeAsync(It.IsAny<Guid>(), It.IsAny<System.Security.Claims.ClaimsPrincipal>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync(ModelReactionOutcome.Disabled);
        var controller = new LikeModelController(_service.Object).WithUser(_userId);

        // Act
        var result = await controller.LikeModel(Guid.NewGuid().ToString(), CancellationToken.None);

        // Assert
        result.ShouldBeOfType<ForbidResult>();
    }

    [Fact(DisplayName = "When the caller cannot access the model, the like controller returns Unauthorized.")]
    public async Task LikeModel_Unauthorized_ReturnsUnauthorized()
    {
        // Arrange
        _service.Setup(s => s.LikeAsync(It.IsAny<Guid>(), It.IsAny<System.Security.Claims.ClaimsPrincipal>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync(ModelReactionOutcome.Unauthorized);
        var controller = new LikeModelController(_service.Object).WithUser(_userId);

        // Act
        var result = await controller.LikeModel(Guid.NewGuid().ToString(), CancellationToken.None);

        // Assert
        result.ShouldBeOfType<UnauthorizedResult>();
    }
}
