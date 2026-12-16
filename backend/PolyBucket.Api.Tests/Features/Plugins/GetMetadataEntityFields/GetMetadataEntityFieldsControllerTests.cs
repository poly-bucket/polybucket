using Microsoft.AspNetCore.Mvc;
using Moq;
using PolyBucket.Api.Features.Plugins.Domain;
using PolyBucket.Api.Features.Plugins.GetMetadataEntityFields.Domain;
using PolyBucket.Api.Features.Plugins.GetMetadataEntityFields.Http;
using Shouldly;

namespace PolyBucket.Api.Tests.Features.Plugins.GetMetadataEntityFields;

public class GetMetadataEntityFieldsControllerTests
{
    [Fact(DisplayName = "When the entity type is blank, GetEntityFields returns BadRequest.")]
    public async Task GetEntityFields_BlankType_ReturnsBadRequest()
    {
        // Arrange
        var service = new Mock<IGetMetadataEntityFieldsService>();
        service.Setup(s => s.GetFieldsAsync(" ")).ReturnsAsync(new MetadataSimpleOutcome<List<MetadataField>> { Status = MetadataRequestStatus.BadRequest });
        var controller = new GetMetadataEntityFieldsController(service.Object);

        // Act
        var result = await controller.GetEntityFields(" ");

        // Assert
        result.Result.ShouldBeOfType<BadRequestObjectResult>();
    }

    [Fact(DisplayName = "When no fields exist, GetEntityFields returns Ok with an empty list.")]
    public async Task GetEntityFields_Empty_ReturnsOk()
    {
        // Arrange
        var value = new List<MetadataField>();
        var service = new Mock<IGetMetadataEntityFieldsService>();
        service.Setup(s => s.GetFieldsAsync("model")).ReturnsAsync(new MetadataSimpleOutcome<List<MetadataField>> { Status = MetadataRequestStatus.Ok, Value = value });
        var controller = new GetMetadataEntityFieldsController(service.Object);

        // Act
        var result = await controller.GetEntityFields("model");

        // Assert
        result.Result.ShouldBeOfType<OkObjectResult>().Value.ShouldBe(value);
    }
}
