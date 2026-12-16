using Moq;
using PolyBucket.Api.Features.Plugins.Domain;
using PolyBucket.Api.Features.Plugins.GetMetadataEntityFields.Domain;
using PolyBucket.Api.Features.Plugins.ValidateMetadata.Domain;
using PolyBucket.Api.Features.Plugins.ValidateMetadata.Http;
using PolyBucket.Api.Features.Plugins.ValidateMetadata.Repository;
using Shouldly;

namespace PolyBucket.Api.Tests.Features.Plugins.ValidateMetadata;

public class ValidateMetadataServiceTests
{
    [Fact(DisplayName = "When the entity type is blank, Validate returns BadRequest.")]
    public async Task Validate_BlankType_ReturnsBadRequest()
    {
        // Arrange
        var service = Service(out _);

        // Act
        var result = await service.ValidateAsync(" ", "1", new MetadataValidationRequest());

        // Assert
        result.Status.ShouldBe(MetadataRequestStatus.BadRequest);
    }

    [Fact(DisplayName = "When the entity id is blank, Validate returns BadRequest.")]
    public async Task Validate_BlankId_ReturnsBadRequest()
    {
        // Arrange
        var service = Service(out _);

        // Act
        var result = await service.ValidateAsync("model", " ", new MetadataValidationRequest());

        // Assert
        result.Status.ShouldBe(MetadataRequestStatus.BadRequest);
    }

    [Fact(DisplayName = "When field values are null, Validate returns BadRequest.")]
    public async Task Validate_NullValues_ReturnsBadRequest()
    {
        // Arrange
        var service = Service(out var repository);

        // Act
        var result = await service.ValidateAsync("model", "1", new MetadataValidationRequest { FieldValues = null! });

        // Assert
        result.Status.ShouldBe(MetadataRequestStatus.BadRequest);
        repository.Verify(r => r.ValidateEntityMetadataAsync(It.IsAny<string>(), It.IsAny<string>(), It.IsAny<Dictionary<string, object>>()), Times.Never);
    }

    [Fact(DisplayName = "When no metadata plugins exist, an empty map is valid.")]
    public async Task Validate_EmptyMap_ReturnsValid()
    {
        // Arrange
        var service = Service(out var repository);
        repository.Setup(r => r.ValidateEntityMetadataAsync("model", "1", It.IsAny<Dictionary<string, object>>()))
            .ReturnsAsync(new MetadataValidationResult { IsValid = true });

        // Act
        var result = await service.ValidateAsync("model", "1", new MetadataValidationRequest { FieldValues = new Dictionary<string, object>() });

        // Assert
        result.Status.ShouldBe(MetadataRequestStatus.Ok);
        result.Value.ShouldNotBeNull();
        result.Value.IsValid.ShouldBeTrue();
    }

    private static ValidateMetadataService Service(out Mock<IValidateMetadataRepository> repository)
    {
        repository = new Mock<IValidateMetadataRepository>();
        return new ValidateMetadataService(repository.Object);
    }
}
