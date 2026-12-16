using Moq;
using PolyBucket.Api.Features.Plugins.Domain;
using PolyBucket.Api.Features.Plugins.GetMetadataEntityFields.Domain;
using PolyBucket.Api.Features.Plugins.GetMetadataEntityFields.Repository;
using Shouldly;

namespace PolyBucket.Api.Tests.Features.Plugins.GetMetadataEntityFields;

public class GetMetadataEntityFieldsServiceTests
{
    [Fact(DisplayName = "When the entity type is blank, GetFields returns BadRequest.")]
    public async Task GetFields_BlankType_ReturnsBadRequest()
    {
        // Arrange
        var repository = new Mock<IGetMetadataEntityFieldsRepository>();
        var service = new GetMetadataEntityFieldsService(repository.Object);

        // Act
        var result = await service.GetFieldsAsync(" ");

        // Assert
        result.Status.ShouldBe(MetadataRequestStatus.BadRequest);
    }

    [Fact(DisplayName = "When no metadata plugins exist, GetFields returns an empty list.")]
    public async Task GetFields_Empty_ReturnsOk()
    {
        // Arrange
        var repository = new Mock<IGetMetadataEntityFieldsRepository>();
        repository.Setup(r => r.GetEntityFieldsAsync("model")).ReturnsAsync(new List<MetadataField>());
        var service = new GetMetadataEntityFieldsService(repository.Object);

        // Act
        var result = await service.GetFieldsAsync("model");

        // Assert
        result.Status.ShouldBe(MetadataRequestStatus.Ok);
        result.Value.ShouldNotBeNull();
        result.Value.ShouldBeEmpty();
    }
}
