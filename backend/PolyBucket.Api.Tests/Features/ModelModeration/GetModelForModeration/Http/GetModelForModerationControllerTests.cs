using System;
using System.Threading;
using System.Threading.Tasks;
using Microsoft.AspNetCore.Mvc;
using Moq;
using PolyBucket.Api.Features.ModelModeration.GetModelForModeration.Http;
using PolyBucket.Api.Features.ModelModeration.ModeratorEditModel.Domain;
using PolyBucket.Api.Features.ModelModeration.ModeratorEditModel.Http;
using PolyBucket.Api.Tests.Testing;
using Shouldly;
using Xunit;

namespace PolyBucket.Api.Tests.Features.ModelModeration.GetModelForModeration.Http;

public class GetModelForModerationControllerTests
{
    private readonly Mock<IModeratorEditModelService> _service = new();
    private readonly Guid _moderatorId = Guid.NewGuid();

    private GetModelForModerationController CreateController(Guid? userId) =>
        new GetModelForModerationController(_service.Object).WithUser(userId);

    [Fact(DisplayName = "Get model for moderation returns Ok when the model exists.")]
    public async Task GetModelForModeration_Found_ReturnsOk()
    {
        // Arrange
        var modelId = Guid.NewGuid();
        var model = new ModeratorEditModelResponseDto { Id = modelId, Name = "Pending" };
        _service.Setup(s => s.GetModelForModerationAsync(modelId, It.IsAny<CancellationToken>())).ReturnsAsync(model);

        // Act
        var result = await CreateController(_moderatorId).GetModelForModeration(modelId, CancellationToken.None);

        // Assert
        result.Result.ShouldBeOfType<OkObjectResult>().Value.ShouldBe(model);
    }

    [Fact(DisplayName = "Get model for moderation returns NotFound when the model is missing.")]
    public async Task GetModelForModeration_Missing_ReturnsNotFound()
    {
        // Arrange
        var modelId = Guid.NewGuid();
        _service.Setup(s => s.GetModelForModerationAsync(modelId, It.IsAny<CancellationToken>())).ReturnsAsync((ModeratorEditModelResponseDto?)null);

        // Act
        var result = await CreateController(_moderatorId).GetModelForModeration(modelId, CancellationToken.None);

        // Assert
        result.Result.ShouldBeOfType<NotFoundObjectResult>();
    }
}
