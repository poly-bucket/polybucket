using Microsoft.AspNetCore.Hosting;

namespace PolyBucket.Api.Features.Models.GenerateModelPreview.Services;

public sealed class ModelPreviewAssetLocator(IWebHostEnvironment environment)
{
    public const string PreviewRootFolder = "model-preview";
    public const string ShellFileName = "shell.html";
    public const string BundleFileName = "preview-renderer.js";

    public string ResolveShellPath()
    {
        var webRoot = environment.WebRootPath;
        if (string.IsNullOrWhiteSpace(webRoot))
        {
            throw new InvalidOperationException("Web root is not configured; cannot load model preview assets.");
        }

        var directory = Path.Combine(webRoot, PreviewRootFolder);
        var shellPath = Path.Combine(directory, ShellFileName);
        var bundlePath = Path.Combine(directory, BundleFileName);

        if (!File.Exists(shellPath) || !File.Exists(bundlePath))
        {
            throw new FileNotFoundException(
                $"Model preview assets are missing. Build them with npm run build in PreviewRenderer. Expected '{bundlePath}'.");
        }

        return shellPath;
    }
}