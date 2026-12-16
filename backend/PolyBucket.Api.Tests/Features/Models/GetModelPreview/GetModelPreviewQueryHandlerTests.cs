using System;
using System.Threading;
using System.Threading.Tasks;
using Microsoft.Extensions.Logging;
using Moq;
using PolyBucket.Api.Features.Models.GetModelPreview.Domain;
using PolyBucket.Api.Features.Models.GetModelPreview.Repository;
using PolyBucket.Database.Entities.Models;
using Shouldly;
using Xunit;

namespace PolyBucket.Api.Tests.Features.Models.GetModelPreview;

public class GetModelPreviewQueryHandlerTests
{
    private readonly Mock<IModelPreviewRepository> _repository = new();
    private readonly GetModelPreviewQueryHandler _handler;

    public GetModelPreviewQueryHandlerTests()
    {
        _handler = new GetModelPreviewQueryHandler(
            _repository.Object,
            new Mock<ILogger<GetModelPreviewQueryHandler>>().Object);
    }

    [Fact(DisplayName = "When no preview row exists, the handler returns Pending and no URL.")]
    public async Task Handle_MissingPreview_ReturnsPending()
    {
        // Arrange
        var modelId = Guid.NewGuid();
        _repository.Setup(r => r.GetPreviewAsync(modelId, "medium")).ReturnsAsync((ModelPreview?)null);

        // Act
        var response = await _handler.Handle(new GetModelPreviewQuery { ModelId = modelId, Size = "medium" }, CancellationToken.None);

        // Assert
        response.ModelId.ShouldBe(modelId);
        response.Size.ShouldBe("medium");
        response.Status.ShouldBe(PreviewStatus.Pending);
        response.PreviewUrl.ShouldBeNull();
    }

    [Fact(DisplayName = "When a completed preview exists, the handler returns its stored fields.")]
    public async Task Handle_CompletedPreview_ReturnsStoredFields()
    {
        // Arrange
        var modelId = Guid.NewGuid();
        var generatedAt = new DateTime(2026, 1, 2, 3, 4, 5, DateTimeKind.Utc);
        _repository.Setup(r => r.GetPreviewAsync(modelId, "large")).ReturnsAsync(new ModelPreview
        {
            ModelId = modelId,
            Size = "large",
            PreviewUrl = "https://cdn.example/preview.png",
            Status = PreviewStatus.Completed,
            ErrorMessage = "none",
            GeneratedAt = generatedAt,
            Width = 800,
            Height = 600,
            FileSizeBytes = 4096
        });

        // Act
        var response = await _handler.Handle(new GetModelPreviewQuery { ModelId = modelId, Size = "large" }, CancellationToken.None);

        // Assert
        response.ModelId.ShouldBe(modelId);
        response.Size.ShouldBe("large");
        response.PreviewUrl.ShouldBe("https://cdn.example/preview.png");
        response.Status.ShouldBe(PreviewStatus.Completed);
        response.ErrorMessage.ShouldBe("none");
        response.GeneratedAt.ShouldBe(generatedAt);
        response.Width.ShouldBe(800);
        response.Height.ShouldBe(600);
        response.FileSizeBytes.ShouldBe(4096);
    }
}
