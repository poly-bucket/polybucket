using Microsoft.AspNetCore.Mvc;
using Moq;
using PolyBucket.Api.Features.Plugins.GetMetadataPlugins.Domain;
using PolyBucket.Api.Features.Plugins.GetMetadataPlugins.Http;
using PolyBucket.Api.Features.Plugins.Services;
using Shouldly;

namespace PolyBucket.Api.Tests.Features.Plugins.GetMetadataPlugins;

public class GetMetadataPluginsControllerTests
{
    [Fact(DisplayName = "When no metadata plugins are registered, GetMetadataPlugins returns Ok with an empty list.")]
    public void GetMetadataPlugins_Empty_ReturnsOk()
    {
        // Arrange
        var service = new Mock<IGetMetadataPluginsService>();
        service.Setup(s => s.GetPlugins()).Returns(new List<MetadataPluginInfo>());
        var controller = new GetMetadataPluginsController(service.Object);

        // Act
        var result = controller.GetMetadataPlugins();

        // Assert
        result.Result.ShouldBeOfType<OkObjectResult>().Value.ShouldBeAssignableTo<List<MetadataPluginInfo>>().ShouldBeEmpty();
    }
}
