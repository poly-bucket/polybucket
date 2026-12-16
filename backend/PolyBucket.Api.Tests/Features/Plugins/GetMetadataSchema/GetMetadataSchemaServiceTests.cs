using Moq;
using PolyBucket.Api.Features.Plugins.Domain;
using PolyBucket.Api.Features.Plugins.GetMetadataEntityFields.Domain;
using PolyBucket.Api.Features.Plugins.GetMetadataSchema.Domain;
using PolyBucket.Api.Features.Plugins.GetMetadataSchema.Repository;
using Shouldly;

namespace PolyBucket.Api.Tests.Features.Plugins.GetMetadataSchema;

public class GetMetadataSchemaServiceTests
{
    [Fact(DisplayName = "When the entity type is blank, GetSchema returns BadRequest.")]
    public async Task GetSchema_BlankType_ReturnsBadRequest()
    {
        // Arrange
        var repository = new Mock<IGetMetadataSchemaRepository>();
        var service = new GetMetadataSchemaService(repository.Object);

        // Act
        var result = await service.GetSchemaAsync(" ");

        // Assert
        result.Status.ShouldBe(MetadataRequestStatus.BadRequest);
    }

    [Fact(DisplayName = "When no metadata plugins exist, GetSchema returns an empty field list.")]
    public async Task GetSchema_Empty_ReturnsOk()
    {
        // Arrange
        var repository = new Mock<IGetMetadataSchemaRepository>();
        repository.Setup(r => r.GetEntityFieldsAsync("model")).ReturnsAsync(new List<MetadataField>());
        repository.Setup(r => r.GetDefaultEntityMetadataAsync("model")).ReturnsAsync(new Dictionary<string, object>());
        var service = new GetMetadataSchemaService(repository.Object);

        // Act
        var result = await service.GetSchemaAsync("model");

        // Assert
        result.Status.ShouldBe(MetadataRequestStatus.Ok);
        result.Value.ShouldNotBeNull();
        result.Value.EntityType.ShouldBe("model");
        result.Value.Fields.ShouldBeEmpty();
    }
}
