using Microsoft.AspNetCore.Hosting;
using Moq;
using PolyBucket.Api.Features.Models.GenerateModelPreview.Services;
using Shouldly;
using Xunit;

namespace PolyBucket.Api.Tests.Features.Models.GenerateModelPreview;

public class ModelPreviewAssetLocatorTests
{
    [Fact]
    public void ResolveShellPath_WhenBundleMissing_ThrowsFileNotFound()
    {
        var temp = Path.Combine(Path.GetTempPath(), "polybucket-preview-test-" + Guid.NewGuid());
        var webRoot = Path.Combine(temp, "wwwroot");
        Directory.CreateDirectory(webRoot);
        try
        {
            var locator = new ModelPreviewAssetLocator(MockEnvironment(webRoot));

            Should.Throw<FileNotFoundException>(() => locator.ResolveShellPath());
        }
        finally
        {
            Directory.Delete(temp, true);
        }
    }

    [Fact]
    public void ResolveShellPath_WhenAssetsPresent_ReturnsShellPath()
    {
        var temp = Path.Combine(Path.GetTempPath(), "polybucket-preview-test-" + Guid.NewGuid());
        var previewDir = Path.Combine(temp, "wwwroot", ModelPreviewAssetLocator.PreviewRootFolder);
        Directory.CreateDirectory(previewDir);
        var shell = Path.Combine(previewDir, ModelPreviewAssetLocator.ShellFileName);
        var bundle = Path.Combine(previewDir, ModelPreviewAssetLocator.BundleFileName);
        File.WriteAllText(shell, "<html></html>");
        File.WriteAllText(bundle, "// bundle");
        try
        {
            var locator = new ModelPreviewAssetLocator(MockEnvironment(Path.Combine(temp, "wwwroot")));

            var path = locator.ResolveShellPath();

            path.ShouldBe(shell);
        }
        finally
        {
            Directory.Delete(temp, true);
        }
    }

    private static IWebHostEnvironment MockEnvironment(string webRoot)
    {
        var mock = new Mock<IWebHostEnvironment>();
        mock.Setup(e => e.WebRootPath).Returns(webRoot);
        return mock.Object;
    }
}