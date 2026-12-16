using PolyBucket.Api.Features.Plugins.GetInstalledPluginAsset.Domain;
using PolyBucket.Api.Features.Plugins.GetInstalledPluginAsset.Repository;
using Shouldly;

namespace PolyBucket.Api.Tests.Features.Plugins.GetInstalledPluginAsset;

public class GetInstalledPluginAssetServiceTests
{
    [Theory(DisplayName = "When an asset resolves, the content type follows the file extension.")]
    [InlineData("theme.css", "text/css")]
    [InlineData("app.js", "application/javascript")]
    [InlineData("notes.txt", "application/octet-stream")]
    public void ResolveAsset_SetsContentType(string fileName, string contentType)
    {
        // Arrange
        var service = new GetInstalledPluginAssetService(new FixedPathRepository(true, fileName));

        // Act
        var result = service.ResolveAsset("sample", fileName);

        // Assert
        result.Found.ShouldBeTrue();
        result.ContentType.ShouldBe(contentType);
    }

    [Fact(DisplayName = "When the path does not resolve, ResolveAsset returns not found.")]
    public void ResolveAsset_Missing_ReturnsNotFound()
    {
        // Arrange
        var service = new GetInstalledPluginAssetService(new FixedPathRepository(false, string.Empty));

        // Act
        var result = service.ResolveAsset("sample", "../secrets.txt");

        // Assert
        result.Found.ShouldBeFalse();
    }

    private sealed class FixedPathRepository(bool found, string fullPath) : IGetInstalledPluginAssetRepository
    {
        public bool TryResolveAssetPath(string pluginId, string assetPath, out string resolvedPath)
        {
            resolvedPath = found ? fullPath : string.Empty;
            return found;
        }
    }
}
