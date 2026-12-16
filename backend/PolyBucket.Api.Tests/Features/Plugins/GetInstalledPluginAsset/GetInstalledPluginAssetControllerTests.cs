using Microsoft.AspNetCore.Mvc;
using Moq;
using PolyBucket.Api.Features.Plugins.GetInstalledPluginAsset.Domain;
using PolyBucket.Api.Features.Plugins.GetInstalledPluginAsset.Http;
using Shouldly;

namespace PolyBucket.Api.Tests.Features.Plugins.GetInstalledPluginAsset;

public class GetInstalledPluginAssetControllerTests
{
    [Fact(DisplayName = "When the asset is missing, GetInstalledPluginAsset returns NotFound.")]
    public void GetInstalledPluginAsset_Missing_ReturnsNotFound()
    {
        // Arrange
        var service = new Mock<IGetInstalledPluginAssetService>();
        service.Setup(s => s.ResolveAsset("missing", "styles/theme.css"))
            .Returns(new InstalledPluginAssetResult { Found = false });
        var controller = new GetInstalledPluginAssetController(service.Object);

        // Act
        var result = controller.GetInstalledPluginAsset("missing", "styles/theme.css");

        // Assert
        result.ShouldBeOfType<NotFoundResult>();
    }
}
