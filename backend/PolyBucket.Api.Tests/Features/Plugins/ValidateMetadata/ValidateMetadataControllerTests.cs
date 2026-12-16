using Microsoft.AspNetCore.Mvc;
using Moq;
using PolyBucket.Api.Features.Plugins.Domain;
using PolyBucket.Api.Features.Plugins.GetMetadataEntityFields.Domain;
using PolyBucket.Api.Features.Plugins.ValidateMetadata.Domain;
using PolyBucket.Api.Features.Plugins.ValidateMetadata.Http;
using Shouldly;

namespace PolyBucket.Api.Tests.Features.Plugins.ValidateMetadata;

public class ValidateMetadataControllerTests
{
    [Fact(DisplayName = "When the request is incomplete, ValidateMetadata returns BadRequest with the error body.")]
    public async Task ValidateMetadata_BadRequest_ReturnsErrorBody()
    {
        // Arrange
        var error = new { message = "Field values are required" };
        var service = new Mock<IValidateMetadataService>();
        service.Setup(s => s.ValidateAsync("model", "1", It.IsAny<MetadataValidationRequest>()))
            .ReturnsAsync(new MetadataSimpleOutcome<MetadataValidationResult> { Status = MetadataRequestStatus.BadRequest, ErrorBody = error });
        var controller = new ValidateMetadataController(service.Object);

        // Act
        var result = await controller.ValidateMetadata("model", "1", new MetadataValidationRequest());

        // Assert
        result.Result.ShouldBeOfType<BadRequestObjectResult>().Value.ShouldBe(error);
    }

    [Fact(DisplayName = "When validation fails, ValidateMetadata returns BadRequest with the result.")]
    public async Task ValidateMetadata_Invalid_ReturnsResult()
    {
        // Arrange
        var value = new MetadataValidationResult { IsValid = false, ErrorMessage = "Required field is missing" };
        var service = new Mock<IValidateMetadataService>();
        service.Setup(s => s.ValidateAsync("model", "1", It.IsAny<MetadataValidationRequest>()))
            .ReturnsAsync(new MetadataSimpleOutcome<MetadataValidationResult> { Status = MetadataRequestStatus.Ok, Value = value });
        var controller = new ValidateMetadataController(service.Object);

        // Act
        var result = await controller.ValidateMetadata("model", "1", new MetadataValidationRequest());

        // Assert
        var badRequest = result.Result.ShouldBeOfType<BadRequestObjectResult>();
        badRequest.Value.ShouldBe(value);
    }

    [Fact(DisplayName = "When validation succeeds, ValidateMetadata returns Ok.")]
    public async Task ValidateMetadata_Valid_ReturnsOk()
    {
        // Arrange
        var value = new MetadataValidationResult { IsValid = true };
        var service = new Mock<IValidateMetadataService>();
        service.Setup(s => s.ValidateAsync("model", "1", It.IsAny<MetadataValidationRequest>()))
            .ReturnsAsync(new MetadataSimpleOutcome<MetadataValidationResult> { Status = MetadataRequestStatus.Ok, Value = value });
        var controller = new ValidateMetadataController(service.Object);

        // Act
        var result = await controller.ValidateMetadata("model", "1", new MetadataValidationRequest { FieldValues = new Dictionary<string, object>() });

        // Assert
        result.Result.ShouldBeOfType<OkObjectResult>().Value.ShouldBe(value);
    }
}
