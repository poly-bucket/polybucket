using System;
using System.Threading;
using System.Threading.Tasks;
using Microsoft.AspNetCore.Mvc;
using Moq;
using PolyBucket.Api.Common;
using PolyBucket.Api.Features.ModelModeration.EditModeratorModel.Http;
using PolyBucket.Api.Features.ModelModeration.ModeratorEditModel.Domain;
using PolyBucket.Api.Features.ModelModeration.ModeratorEditModel.Http;
using PolyBucket.Api.Tests.Testing;
using PolyBucket.Database.Entities.ModelModeration;
using Shouldly;
using Xunit;

namespace PolyBucket.Api.Tests.Features.ModelModeration.ModeratorEditModel.Http;

public class ModeratorEditModelControllerTests
{
    private readonly Mock<IModeratorEditModelService> _service = new();
    private readonly Guid _moderatorId = Guid.NewGuid();

    private EditModeratorModelController CreateEditController(Guid? userId) =>
        new EditModeratorModelController(_service.Object).WithUser(userId);

    private static ModeratorEditModelRequestDto EditRequest() => new()
    {
        Name = "Updated name",
        Description = "Updated description with enough length",
        Action = ModerationAction.Edit
    };

    [Fact(DisplayName = "When edit succeeds, the controller returns Ok with the model.")]
    public async Task EditModel_Valid_ReturnsOk()
    {
        // Arrange
        var modelId = Guid.NewGuid();
        var model = new ModeratorEditModelResponseDto { Id = modelId, Name = "Updated name" };
        _service
            .Setup(s => s.EditModelAsync(modelId, _moderatorId, It.IsAny<ModeratorEditModelRequestDto>(), It.IsAny<string?>(), It.IsAny<string>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync(model);

        // Act
        var result = await CreateEditController(_moderatorId).EditModel(modelId, EditRequest(), CancellationToken.None);

        // Assert
        result.Result.ShouldBeOfType<OkObjectResult>().Value.ShouldBe(model);
    }

    [Fact(DisplayName = "When the model is missing on edit, the controller returns NotFound.")]
    public async Task EditModel_Missing_ReturnsNotFound()
    {
        // Arrange
        var modelId = Guid.NewGuid();
        _service
            .Setup(s => s.EditModelAsync(modelId, _moderatorId, It.IsAny<ModeratorEditModelRequestDto>(), It.IsAny<string?>(), It.IsAny<string>(), It.IsAny<CancellationToken>()))
            .ThrowsAsync(new NotFoundException("Model"));

        // Act
        var result = await CreateEditController(_moderatorId).EditModel(modelId, EditRequest(), CancellationToken.None);

        // Assert
        result.Result.ShouldBeOfType<NotFoundObjectResult>();
    }

    [Fact(DisplayName = "When the caller has no user id claim on edit, the controller returns Unauthorized.")]
    public async Task EditModel_NoUser_ReturnsUnauthorized()
    {
        // Act
        var result = await CreateEditController(null).EditModel(Guid.NewGuid(), EditRequest(), CancellationToken.None);

        // Assert
        result.Result.ShouldBeOfType<UnauthorizedObjectResult>();
        _service.VerifyNoOtherCalls();
    }

    [Fact(DisplayName = "When the service throws an unexpected error, the controller returns BadRequest.")]
    public async Task EditModel_UnexpectedError_ReturnsBadRequest()
    {
        // Arrange
        var modelId = Guid.NewGuid();
        _service
            .Setup(s => s.EditModelAsync(modelId, _moderatorId, It.IsAny<ModeratorEditModelRequestDto>(), It.IsAny<string?>(), It.IsAny<string>(), It.IsAny<CancellationToken>()))
            .ThrowsAsync(new InvalidOperationException("boom"));

        // Act
        var result = await CreateEditController(_moderatorId).EditModel(modelId, EditRequest(), CancellationToken.None);

        // Assert
        var badRequest = result.Result.ShouldBeOfType<BadRequestObjectResult>();
        badRequest.Value.ShouldBeOfType<string>().ShouldContain("boom");
    }
}
