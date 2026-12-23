using System.Security.Claims;
using MediatR;
using Microsoft.AspNetCore.Http;
using Moq;
using PolyBucket.Api.Features.Files.Domain;
using PolyBucket.Api.Features.Mcp.Tools;
using PolyBucket.Api.Features.Models.DownloadModel.Domain;
using PolyBucket.Api.Features.Models.DownloadModel.Repository;
using PolyBucket.Database.Entities.Models.Enums;
using PolyBucket.Storage;
using Shouldly;
using Xunit;
using ModelDownloadAccessResult = PolyBucket.Api.Features.Files.Domain.ModelDownloadAccessResult;

namespace PolyBucket.Api.Tests.Features.Mcp.Tools;

public class McpModelToolsTests
{
    private readonly Mock<IMediator> _mediator = new();
    private readonly Mock<IDownloadModelRepository> _downloadRepository = new();
    private readonly Mock<IModelFileAccessEvaluator> _accessEvaluator = new();
    private readonly Mock<IStorageService> _storage = new();
    private readonly Mock<IHttpContextAccessor> _httpContextAccessor = new();

    [Fact(DisplayName = "download_model returns HTTP ZIP guidance for multi-file models.")]
    public async Task DownloadModel_MultiFile_ReturnsZipHttpGuidance()
    {
        // Arrange
        var modelId = Guid.NewGuid();
        var authorId = Guid.NewGuid();
        var userId = authorId;
        var bundle = new DownloadModelBundle
        {
            Id = modelId,
            Name = "multi",
            AuthorId = authorId,
            Privacy = PrivacySettings.Public,
            Files =
            [
                new DownloadModelFileItem
                {
                    Id = Guid.NewGuid(),
                    Name = "a.stl",
                    Path = "models/a.stl",
                    MimeType = "application/octet-stream"
                },
                new DownloadModelFileItem
                {
                    Id = Guid.NewGuid(),
                    Name = "b.stl",
                    Path = "models/b.stl",
                    MimeType = "application/octet-stream"
                }
            ]
        };

        _downloadRepository
            .Setup(repo => repo.GetBundleForDownloadAsync(modelId, It.IsAny<CancellationToken>()))
            .ReturnsAsync(bundle);
        _accessEvaluator
            .Setup(evaluator => evaluator.CanDownloadModelAsync(It.IsAny<Database.Entities.Models.Model>(), It.IsAny<ClaimsPrincipal>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync(ModelDownloadAccessResult.Allowed);

        var httpContext = new DefaultHttpContext
        {
            User = new ClaimsPrincipal(new ClaimsIdentity(
                [new Claim(ClaimTypes.NameIdentifier, userId.ToString())],
                "Test"))
        };
        _httpContextAccessor.Setup(accessor => accessor.HttpContext).Returns(httpContext);

        var tools = CreateTools();

        // Act
        var json = await tools.download_model(modelId, CancellationToken.None);

        // Assert
        json.ShouldContain("/api/models/");
        json.ShouldContain("/download");
        json.ShouldContain("same API key");
    }

    [Fact(DisplayName = "upload_model returns HTTP multipart guidance with the same API key message.")]
    public async Task UploadModel_ReturnsHttpGuidanceWithApiKeyMessage()
    {
        // Arrange
        var tools = CreateTools();

        // Act
        var json = await tools.upload_model("Test model", "desc");

        // Assert
        json.ShouldContain("/api/models");
        json.ShouldContain("multipart/form-data");
        json.ShouldContain("same API key");
    }

    private McpModelTools CreateTools() =>
        new(
            _mediator.Object,
            _downloadRepository.Object,
            _accessEvaluator.Object,
            _storage.Object,
            _httpContextAccessor.Object);
}