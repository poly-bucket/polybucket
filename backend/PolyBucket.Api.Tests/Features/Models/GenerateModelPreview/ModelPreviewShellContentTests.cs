using Shouldly;
using Xunit;

namespace PolyBucket.Api.Tests.Features.Models.GenerateModelPreview;

public class ModelPreviewShellContentTests
{
    [Fact]
    public void SourceShell_DoesNotReferencePublicCdns()
    {
        var repoRoot = FindRepositoryRoot();
        var shellPath = Path.Combine(
            repoRoot,
            "backend",
            "PolyBucket.Api",
            "PreviewRenderer",
            "src",
            "shell.html");
        var bundlePath = Path.Combine(
            repoRoot,
            "backend",
            "PolyBucket.Api",
            "wwwroot",
            "model-preview",
            "preview-renderer.js");

        File.Exists(shellPath).ShouldBeTrue();
        File.Exists(bundlePath).ShouldBeTrue();

        var shell = File.ReadAllText(shellPath);
        var bundle = File.ReadAllText(bundlePath);

        shell.ShouldNotContain("cdnjs.cloudflare.com");
        shell.ShouldNotContain("cdn.jsdelivr.net");
        shell.ShouldContain("./preview-renderer.js");
        bundle.ShouldNotContain("cdnjs.cloudflare.com");
        bundle.ShouldNotContain("cdn.jsdelivr.net");
    }

    private static string FindRepositoryRoot()
    {
        var dir = new DirectoryInfo(AppContext.BaseDirectory);
        while (dir != null)
        {
            if (File.Exists(Path.Combine(dir.FullName, "PolyBucket.sln")))
            {
                return dir.FullName;
            }

            dir = dir.Parent;
        }

        throw new InvalidOperationException("Could not locate repository root.");
    }
}