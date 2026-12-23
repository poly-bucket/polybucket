using System.IO.Compression;
using System.Text;
using Microsoft.Extensions.Logging.Abstractions;
using PolyBucket.Api.Features.Plugins.Domain;
using PolyBucket.Api.Features.Plugins.Services;
using Shouldly;
using Xunit;

namespace PolyBucket.Api.Tests.Features.Plugins.Services;

public class PluginInstallationServiceTests : IDisposable
{
    private readonly string _pluginsRoot;
    private readonly PluginInstallationService _service;

    public PluginInstallationServiceTests()
    {
        _pluginsRoot = Path.Combine(Path.GetTempPath(), Guid.NewGuid().ToString());
        Directory.CreateDirectory(_pluginsRoot);

        _service = new PluginInstallationService(
            new FakeArchiveDownloader(CreateDarkThemeArchiveBytes()),
            new PluginManifestValidator(NullLogger<PluginManifestValidator>.Instance),
            NullLogger<PluginInstallationService>.Instance);

        typeof(PluginInstallationService)
            .GetField("_pluginsPath", System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Instance)!
            .SetValue(_service, _pluginsRoot);
    }

    [Fact(DisplayName = "When a frontend-only plugin installs, RestartRequired is false and CSS is copied.")]
    public async Task InstallFromArchive_FrontendPlugin_SetsRestartRequiredFalse()
    {
        // Arrange
        var archive = CreateDarkThemeArchiveBytes();

        // Act
        var result = await _service.InstallFromArchiveBytesAsync(archive, null);

        // Assert
        result.Success.ShouldBeTrue();
        result.RestartRequired.ShouldBeFalse();
        File.Exists(Path.Combine(_pluginsRoot, "dark-theme-plugin", "styles", "dark-theme.css")).ShouldBeTrue();
    }

    [Fact(DisplayName = "When an API-target plugin installs, RestartRequired is true.")]
    public async Task InstallFromArchive_ApiPlugin_SetsRestartRequiredTrue()
    {
        // Arrange
        var archive = CreateManifestArchive(
            "sample-api-plugin",
            "Sample API Plugin",
            new[] { "api" },
            Array.Empty<string>());

        // Act
        var result = await _service.InstallFromArchiveBytesAsync(archive, null);

        // Assert
        result.Success.ShouldBeTrue();
        result.RestartRequired.ShouldBeTrue();
        result.Message.ShouldContain("Restart or reload");
    }

    [Fact(DisplayName = "When the archive entry escapes the extraction directory, install fails.")]
    public async Task InstallFromArchive_ZipSlip_Fails()
    {
        // Arrange
        using var stream = new MemoryStream();
        using (var archive = new ZipArchive(stream, ZipArchiveMode.Create, true))
        {
            archive.CreateEntry("../escape.txt");
        }

        // Act
        var result = await _service.InstallFromArchiveBytesAsync(stream.ToArray(), null);

        // Assert
        result.Success.ShouldBeFalse();
        result.Message.ShouldContain("extraction directory");
    }

    [Fact(DisplayName = "When the manifest id escapes the plugins root, install fails.")]
    public async Task InstallFromArchive_TraversalPluginId_Fails()
    {
        // Arrange
        var archive = CreateManifestArchive(
            "../evil-plugin",
            "Evil",
            Array.Empty<string>(),
            Array.Empty<string>());

        // Act
        var result = await _service.InstallFromArchiveBytesAsync(archive, null);

        // Assert
        result.Success.ShouldBeFalse();
        result.Message.ShouldContain("Invalid plugin identifier");
    }

    [Fact(DisplayName = "When asset path escapes the plugin directory, TryResolveAssetPath returns false.")]
    public void TryResolveAssetPath_RejectsPathTraversal()
    {
        // Arrange
        var pluginDir = Path.Combine(_pluginsRoot, "dark-theme-plugin");
        Directory.CreateDirectory(pluginDir);
        File.WriteAllText(Path.Combine(pluginDir, "polybucket-plugin.json"), "{}");

        // Act
        var allowed = _service.TryResolveAssetPath("dark-theme-plugin", "../secrets.txt", out _);

        // Assert
        allowed.ShouldBeFalse();
    }

    [Fact(DisplayName = "When the archive has no manifest, install fails.")]
    public async Task InstallFromArchive_MissingManifest_Fails()
    {
        // Arrange
        using var stream = new MemoryStream();
        using (var archive = new ZipArchive(stream, ZipArchiveMode.Create, true))
        {
            var entry = archive.CreateEntry("readme.txt");
            using var writer = new StreamWriter(entry.Open(), Encoding.UTF8);
            writer.Write("no manifest");
        }

        // Act
        var result = await _service.InstallFromArchiveBytesAsync(stream.ToArray(), null);

        // Assert
        result.Success.ShouldBeFalse();
        result.Message.ShouldContain("manifest");
    }

    [Fact(DisplayName = "When a marketplace listing has no repository URL, install fails.")]
    public async Task InstallFromMarketplace_BlankRepositoryUrl_Fails()
    {
        // Arrange
        var listing = new MarketplacePluginDetails { RepositoryUrl = " " };

        // Act
        var result = await _service.InstallFromMarketplaceAsync(listing);

        // Assert
        result.Success.ShouldBeFalse();
        result.Message.ShouldContain("repository URL");
    }

    [Fact(DisplayName = "When the asset path is blank, TryResolveAssetPath returns false.")]
    public void TryResolveAssetPath_BlankPath_ReturnsFalse()
    {
        // Arrange
        var pluginDir = Path.Combine(_pluginsRoot, "dark-theme-plugin");
        Directory.CreateDirectory(pluginDir);

        // Act
        var allowed = _service.TryResolveAssetPath("dark-theme-plugin", " ", out _);

        // Assert
        allowed.ShouldBeFalse();
    }

    [Fact(DisplayName = "When the plugin id leaves the plugins root, TryResolveAssetPath returns false.")]
    public void TryResolveAssetPath_OutsidePluginRoot_ReturnsFalse()
    {
        // Arrange
        var outside = Path.Combine(Path.GetDirectoryName(_pluginsRoot)!, "outside.txt");
        File.WriteAllText(outside, "secret");

        // Act
        var allowed = _service.TryResolveAssetPath("../outside", "outside.txt", out _);

        // Assert
        allowed.ShouldBeFalse();
        File.Delete(outside);
    }

    [Fact(DisplayName = "When a css file exists in the plugin directory, TryResolveAssetPath returns true.")]
    public void TryResolveAssetPath_ExistingCss_ReturnsTrue()
    {
        // Arrange
        var cssPath = Path.Combine(_pluginsRoot, "dark-theme-plugin", "styles", "dark-theme.css");
        Directory.CreateDirectory(Path.GetDirectoryName(cssPath)!);
        File.WriteAllText(cssPath, ".test{}");

        // Act
        var allowed = _service.TryResolveAssetPath("dark-theme-plugin", "styles/dark-theme.css", out var fullPath);

        // Assert
        allowed.ShouldBeTrue();
        fullPath.ShouldBe(Path.GetFullPath(cssPath));
    }

    public void Dispose()
    {
        if (Directory.Exists(_pluginsRoot))
        {
            Directory.Delete(_pluginsRoot, true);
        }
    }

    private static byte[] CreateDarkThemeArchiveBytes() =>
        CreateManifestArchive(
            "dark-theme-plugin",
            "Dark Theme",
            new[] { "frontend" },
            new[] { "styles/dark-theme.css" });

    private static byte[] CreateManifestArchive(
        string id,
        string name,
        string[] targets,
        string[] cssAssets)
    {
        var manifest = $$"""
        {
          "id": "{{id}}",
          "name": "{{name}}",
          "version": "1.0.0",
          "author": "Test",
          "description": "Test plugin",
          "type": "theme",
          "targets": [{{string.Join(",", targets.Select(t => $"\"{t}\""))}}],
          "assets": { "css": [{{string.Join(",", cssAssets.Select(c => $"\"{c}\""))}}], "js": [], "images": [] }
        }
        """;

        using var stream = new MemoryStream();
        using (var archive = new ZipArchive(stream, ZipArchiveMode.Create, true))
        {
            var entry = archive.CreateEntry("repo-main/polybucket-plugin.json");
            using (var writer = new StreamWriter(entry.Open(), Encoding.UTF8))
            {
                writer.Write(manifest);
            }

            foreach (var css in cssAssets)
            {
                var cssEntry = archive.CreateEntry($"repo-main/{css}");
                using (var cssWriter = new StreamWriter(cssEntry.Open(), Encoding.UTF8))
                {
                    cssWriter.Write(".test{}");
                }
            }
        }

        return stream.ToArray();
    }

    private sealed class FakeArchiveDownloader(byte[] bytes) : IPluginArchiveDownloader
    {
        public Task<PluginArchiveDownloadResult> DownloadRepositoryArchiveAsync(
            string repositoryUrl,
            string branch,
            CancellationToken cancellationToken = default) =>
            Task.FromResult(new PluginArchiveDownloadResult { Success = true, ArchiveBytes = bytes });
    }

}
