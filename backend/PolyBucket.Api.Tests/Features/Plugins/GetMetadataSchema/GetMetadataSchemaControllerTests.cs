using Microsoft.AspNetCore.Mvc;
using Moq;
using PolyBucket.Api.Features.Plugins.GetMetadataEntityFields.Domain;
using PolyBucket.Api.Features.Plugins.GetMetadataSchema.Domain;
using PolyBucket.Api.Features.Plugins.GetMetadataSchema.Http;
using Shouldly;

namespace PolyBucket.Api.Tests.Features.Plugins.GetMetadataSchema;

public class GetMetadataSchemaControllerTests
{
    [Fact(DisplayName = "When the entity type is blank, GetMetadataSchema returns BadRequest.")]
    public async Task GetMetadataSchema_BlankType_ReturnsBadRequest()
    {
        // Arrange
        var service = new Mock<IGetMetadataSchemaService>();
        service.Setup(s => s.GetSchemaAsync(" ")).ReturnsAsync(new MetadataSimpleOutcome<MetadataSchema> { Status = MetadataRequestStatus.BadRequest });
        var controller = new GetMetadataSchemaController(service.Object);

        // Act
        var result = await controller.GetMetadataSchema(" ");

        // Assert
        result.Result.ShouldBeOfType<BadRequestObjectResult>();
    }

    [Fact(DisplayName = "When a schema is built, GetMetadataSchema returns Ok.")]
    public async Task GetMetadataSchema_ReturnsOk()
    {
        // Arrange
        var value = new MetadataSchema { EntityType = "model" };
        var service = new Mock<IGetMetadataSchemaService>();
        service.Setup(s => s.GetSchemaAsync("model")).ReturnsAsync(new MetadataSimpleOutcome<MetadataSchema> { Status = MetadataRequestStatus.Ok, Value = value });
        var controller = new GetMetadataSchemaController(service.Object);

        // Act
        var result = await controller.GetMetadataSchema("model");

        // Assert
        result.Result.ShouldBeOfType<OkObjectResult>().Value.ShouldBe(value);
    }
}
