using Moq;
using PolyBucket.Api.Features.Plugins.GetMetadataEntityFields.Domain;
using PolyBucket.Api.Features.Plugins.TransformMetadata.Domain;
using PolyBucket.Api.Features.Plugins.TransformMetadata.Http;
using PolyBucket.Api.Features.Plugins.TransformMetadata.Repository;
using Shouldly;

namespace PolyBucket.Api.Tests.Features.Plugins.TransformMetadata;

public class TransformMetadataServiceTests
{
    [Fact(DisplayName = "When the entity type is blank, Transform returns BadRequest.")]
    public async Task Transform_BlankType_ReturnsBadRequest()
    {
        // Arrange
        var repository = new Mock<ITransformMetadataRepository>();
        var service = new TransformMetadataService(repository.Object);

        // Act
        var result = await service.TransformAsync(" ", new MetadataTransformRequest());

        // Assert
        result.Status.ShouldBe(MetadataRequestStatus.BadRequest);
    }

    [Fact(DisplayName = "When field values are null, Transform returns BadRequest.")]
    public async Task Transform_NullValues_ReturnsBadRequest()
    {
        // Arrange
        var repository = new Mock<ITransformMetadataRepository>();
        var service = new TransformMetadataService(repository.Object);

        // Act
        var result = await service.TransformAsync("model", new MetadataTransformRequest { FieldValues = null! });

        // Assert
        result.Status.ShouldBe(MetadataRequestStatus.BadRequest);
        repository.Verify(r => r.TransformEntityMetadataAsync(It.IsAny<string>(), It.IsAny<Dictionary<string, object>>()), Times.Never);
    }
}
