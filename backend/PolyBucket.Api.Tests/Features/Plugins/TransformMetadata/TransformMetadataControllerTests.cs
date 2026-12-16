using Microsoft.AspNetCore.Mvc;
using Moq;
using PolyBucket.Api.Features.Plugins.GetMetadataEntityFields.Domain;
using PolyBucket.Api.Features.Plugins.TransformMetadata.Domain;
using PolyBucket.Api.Features.Plugins.TransformMetadata.Http;
using Shouldly;

namespace PolyBucket.Api.Tests.Features.Plugins.TransformMetadata;

public class TransformMetadataControllerTests
{
    [Fact(DisplayName = "When field values are missing, TransformMetadata returns BadRequest.")]
    public async Task TransformMetadata_NullValues_ReturnsBadRequest()
    {
        // Arrange
        var service = new Mock<ITransformMetadataService>();
        service.Setup(s => s.TransformAsync("model", It.IsAny<MetadataTransformRequest>()))
            .ReturnsAsync(new MetadataSimpleOutcome<Dictionary<string, object>> { Status = MetadataRequestStatus.BadRequest });
        var controller = new TransformMetadataController(service.Object);

        // Act
        var result = await controller.TransformMetadata("model", new MetadataTransformRequest { FieldValues = null! });

        // Assert
        result.Result.ShouldBeOfType<BadRequestObjectResult>();
    }

    [Fact(DisplayName = "When field values are present, TransformMetadata returns Ok.")]
    public async Task TransformMetadata_ReturnsOk()
    {
        // Arrange
        var value = new Dictionary<string, object>();
        var service = new Mock<ITransformMetadataService>();
        service.Setup(s => s.TransformAsync("model", It.IsAny<MetadataTransformRequest>()))
            .ReturnsAsync(new MetadataSimpleOutcome<Dictionary<string, object>> { Status = MetadataRequestStatus.Ok, Value = value });
        var controller = new TransformMetadataController(service.Object);

        // Act
        var result = await controller.TransformMetadata("model", new MetadataTransformRequest());

        // Assert
        result.Result.ShouldBeOfType<OkObjectResult>().Value.ShouldBe(value);
    }
}
