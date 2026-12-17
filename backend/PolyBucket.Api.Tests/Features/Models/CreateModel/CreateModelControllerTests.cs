using System;
using System.Security.Claims;
using System.Threading;
using System.Threading.Tasks;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;
using Microsoft.Extensions.Logging;
using Moq;
using PolyBucket.Api.Features.ModelModeration.Domain;
using PolyBucket.Api.Features.Models.CreateModel.Domain;
using PolyBucket.Api.Features.Models.CreateModel.Http;
using PolyBucket.Api.Features.Models.CreateModel.Repository;
using PolyBucket.Api.Features.Models.GenerateModelPreview.Domain;
using PolyBucket.Api.Features.Models.Upload;
using PolyBucket.Api.Features.Models.UploadValidation.Domain;
using PolyBucket.Api.Features.SystemSettings.Services;
using PolyBucket.Database.Entities.Models;
using PolyBucket.Database.Entities.Models.Enums;
using Shouldly;
using Xunit;

namespace PolyBucket.Api.Tests.Features.Models.CreateModel;

public class CreateModelControllerTests
{
    private readonly Mock<ICreateModelRepository> _repository = new();
    private readonly Mock<IStorageService> _storage = new();
    private readonly Mock<IModelModerationEnqueueService> _moderation = new();
    private readonly Mock<IModelPreviewQueue> _previews = new();
    private readonly Mock<IModelUploadValidator> _uploadValidator = new();
    private readonly Mock<IModelMetadataValidator> _metadataValidator = new();
    private readonly Mock<IModelMetadataPolicy> _metadataPolicy = new();
    private readonly Mock<ISiteModelUploadPolicy> _uploadPolicy = new();
    private readonly Mock<ISiteModelFeaturePolicy> _featurePolicy = new();
    private readonly Mock<ISiteUploadCompressionPolicy> _compression = new();
    private readonly CreateModelController _controller;

    public CreateModelControllerTests()
    {
        _uploadValidator.Setup(v => v.ValidateAsync(It.IsAny<IFormFile[]>(), It.IsAny<CancellationToken>())).ReturnsAsync((string?)null);
        _metadataPolicy.Setup(p => p.GetSnapshotAsync(It.IsAny<CancellationToken>()))
            .ReturnsAsync(ModelMetadataPolicySnapshot.FailClosed with { RequireModelDescription = false, RequireLicenseSelection = false, RequireThumbnail = false });
        _metadataValidator.Setup(v => v.ValidateCreateMetadata(
                It.IsAny<ModelMetadataPolicySnapshot>(),
                It.IsAny<string?>(),
                It.IsAny<string?>(),
                It.IsAny<LicenseTypes?>(),
                It.IsAny<bool>(),
                It.IsAny<bool>(),
                It.IsAny<bool>(),
                It.IsAny<string?>(),
                It.IsAny<IFormFile[]>()))
            .Returns((string?)null);
        _uploadPolicy.Setup(p => p.GetDefaultModelPrivacyAsync(It.IsAny<CancellationToken>())).ReturnsAsync(PrivacySettings.Public);
        _featurePolicy.Setup(p => p.ValidateModelCreationQuotaAsync(It.IsAny<Guid>(), It.IsAny<CancellationToken>(), It.IsAny<bool>()))
            .ReturnsAsync(ModelCreationQuotaOutcome.Allowed);
        _compression.Setup(p => p.ShouldCompressAsync(It.IsAny<string>(), It.IsAny<CancellationToken>())).ReturnsAsync(false);
        _storage.Setup(s => s.UploadAsync(It.IsAny<string>(), It.IsAny<Stream>(), It.IsAny<string>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync("models/stored.stl");
        _repository.Setup(r => r.CreateModelAsync(It.IsAny<Model>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync((Model model, CancellationToken _) => model);

        var service = new CreateModelService(
            _repository.Object,
            _storage.Object,
            _moderation.Object,
            _previews.Object,
            _uploadValidator.Object,
            _metadataValidator.Object,
            _metadataPolicy.Object,
            _uploadPolicy.Object,
            _featurePolicy.Object,
            new Mock<IAnonymousUploadAuthorProvider>().Object,
            _compression.Object,
            new Mock<ILogger<CreateModelService>>().Object);
        _controller = new CreateModelController(service, new Mock<ILogger<CreateModelController>>().Object);
        var userId = Guid.NewGuid();
        _controller.ControllerContext = new ControllerContext
        {
            HttpContext = new DefaultHttpContext
            {
                User = new ClaimsPrincipal(new ClaimsIdentity([new Claim(ClaimTypes.NameIdentifier, userId.ToString())], "test"))
            }
        };
    }

    [Fact(DisplayName = "When the service creates a model, the controller returns Created.")]
    public async Task CreateModel_Success_ReturnsCreated()
    {
        // Arrange
        var file = File("boat.stl");

        // Act
        var result = await _controller.CreateModel(
            "Boat",
            "A boat",
            [file],
            null,
            "public",
            null,
            false,
            false,
            false,
            false,
            null,
            CancellationToken.None);

        // Assert
        var created = result.Result.ShouldBeOfType<CreatedAtActionResult>();
        created.StatusCode.ShouldBe(StatusCodes.Status201Created);
        created.Value.ShouldBeOfType<CreateModelResponse>().Model.Name.ShouldBe("Boat");
    }

    [Fact(DisplayName = "When validation fails, the controller returns BadRequest.")]
    public async Task CreateModel_ValidationException_ReturnsBadRequest()
    {
        // Act
        var result = await _controller.CreateModel(
            "Boat",
            null,
            [],
            null,
            null,
            null,
            false,
            false,
            false,
            false,
            null,
            CancellationToken.None);

        // Assert
        var badRequest = result.Result.ShouldBeOfType<BadRequestObjectResult>();
        badRequest.Value.ShouldBe("At least one file is required");
    }

    [Fact(DisplayName = "When the service throws an unexpected error, the controller returns 500.")]
    public async Task CreateModel_UnexpectedException_Returns500()
    {
        // Arrange
        _uploadValidator.Setup(v => v.ValidateAsync(It.IsAny<IFormFile[]>(), It.IsAny<CancellationToken>()))
            .ThrowsAsync(new InvalidOperationException("storage"));

        // Act
        var result = await _controller.CreateModel(
            "Boat",
            null,
            [File("boat.stl")],
            null,
            null,
            null,
            false,
            false,
            false,
            false,
            null,
            CancellationToken.None);

        // Assert
        var status = result.Result.ShouldBeOfType<ObjectResult>();
        status.StatusCode.ShouldBe(StatusCodes.Status500InternalServerError);
        status.Value.ShouldBe("An error occurred while creating the model");
    }

    private static IFormFile File(string name)
    {
        var bytes = new byte[32];
        var file = new Mock<IFormFile>();
        file.Setup(f => f.FileName).Returns(name);
        file.Setup(f => f.Length).Returns(bytes.Length);
        file.Setup(f => f.ContentType).Returns("application/octet-stream");
        file.Setup(f => f.OpenReadStream()).Returns(() => new MemoryStream(bytes));
        return file.Object;
    }
}
