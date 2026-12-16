using Moq;
using PolyBucket.Api.Features.Plugins.GetDefaultMetadata.Domain;
using PolyBucket.Api.Features.Plugins.GetDefaultMetadata.Repository;
using PolyBucket.Api.Features.Plugins.GetMetadataEntityFields.Domain;
using Shouldly;

namespace PolyBucket.Api.Tests.Features.Plugins.GetDefaultMetadata;

public class GetDefaultMetadataServiceTests
{
    [Fact(DisplayName = "When the entity type is blank, GetDefaults returns BadRequest.")]
    public async Task GetDefaults_BlankType_ReturnsBadRequest()
    {
        // Arrange
        var repository = new Mock<IGetDefaultMetadataRepository>();
        var service = new GetDefaultMetadataService(repository.Object);

        // Act
        var result = await service.GetDefaultsAsync(" ");

        // Assert
        result.Status.ShouldBe(MetadataRequestStatus.BadRequest);
    }

    [Fact(DisplayName = "When no metadata plugins exist, GetDefaults returns an empty map.")]
    public async Task GetDefaults_Empty_ReturnsOk()
    {
        // Arrange
        var repository = new Mock<IGetDefaultMetadataRepository>();
        repository.Setup(r => r.GetDefaultEntityMetadataAsync("model")).ReturnsAsync(new Dictionary<string, object>());
        var service = new GetDefaultMetadataService(repository.Object);

        // Act
        var result = await service.GetDefaultsAsync("model");

        // Assert
        result.Status.ShouldBe(MetadataRequestStatus.Ok);
        result.Value.ShouldNotBeNull();
        result.Value.ShouldBeEmpty();
    }
}
