using Microsoft.AspNetCore.Mvc;
using Moq;
using PolyBucket.Api.Features.Plugins.GetDefaultMetadata.Domain;
using PolyBucket.Api.Features.Plugins.GetDefaultMetadata.Http;
using PolyBucket.Api.Features.Plugins.GetMetadataEntityFields.Domain;
using Shouldly;

namespace PolyBucket.Api.Tests.Features.Plugins.GetDefaultMetadata;

public class GetDefaultMetadataControllerTests
{
    [Fact(DisplayName = "When the entity type is blank, GetDefaultMetadata returns BadRequest.")]
    public async Task GetDefaultMetadata_BlankType_ReturnsBadRequest()
    {
        // Arrange
        var service = new Mock<IGetDefaultMetadataService>();
        service.Setup(s => s.GetDefaultsAsync(" ")).ReturnsAsync(new MetadataSimpleOutcome<Dictionary<string, object>> { Status = MetadataRequestStatus.BadRequest });
        var controller = new GetDefaultMetadataController(service.Object);

        // Act
        var result = await controller.GetDefaultMetadata(" ");

        // Assert
        result.Result.ShouldBeOfType<BadRequestObjectResult>();
    }

    [Fact(DisplayName = "When defaults exist, GetDefaultMetadata returns Ok.")]
    public async Task GetDefaultMetadata_ReturnsOk()
    {
        // Arrange
        var value = new Dictionary<string, object>();
        var service = new Mock<IGetDefaultMetadataService>();
        service.Setup(s => s.GetDefaultsAsync("model")).ReturnsAsync(new MetadataSimpleOutcome<Dictionary<string, object>> { Status = MetadataRequestStatus.Ok, Value = value });
        var controller = new GetDefaultMetadataController(service.Object);

        // Act
        var result = await controller.GetDefaultMetadata("model");

        // Assert
        result.Result.ShouldBeOfType<OkObjectResult>().Value.ShouldBe(value);
    }
}
