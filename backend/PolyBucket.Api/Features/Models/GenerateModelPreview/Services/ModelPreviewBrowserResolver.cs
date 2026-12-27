using Microsoft.Extensions.Options;
using PolyBucket.Api.Features.Models.GenerateModelPreview.Domain;
using PuppeteerSharp;

namespace PolyBucket.Api.Features.Models.GenerateModelPreview.Services;

public sealed class ModelPreviewBrowserResolver(IOptions<ModelPreviewOptions> options) : IModelPreviewBrowserResolver
{
    private readonly ModelPreviewOptions _options = options.Value;

    public async Task<string> ResolveExecutablePathAsync(CancellationToken cancellationToken = default)
    {
        var configured = _options.BrowserExecutablePath
            ?? Environment.GetEnvironmentVariable("PUPPETEER_EXECUTABLE_PATH");

        if (!string.IsNullOrWhiteSpace(configured))
        {
            if (!File.Exists(configured))
            {
                throw new ModelPreviewBrowserUnavailableException(
                    $"Configured Chromium executable was not found at '{configured}'.");
            }

            return configured;
        }

        if (!_options.AllowRuntimeBrowserDownload)
        {
            throw new ModelPreviewBrowserUnavailableException(
                "No Chromium executable is configured. Set ModelPreviews:BrowserExecutablePath or PUPPETEER_EXECUTABLE_PATH, " +
                "or enable ModelPreviews:AllowRuntimeBrowserDownload for local development only.");
        }

        var fetcher = new BrowserFetcher();
        var installed = await fetcher.DownloadAsync();
        var downloaded = installed.GetExecutablePath();
        if (string.IsNullOrWhiteSpace(downloaded) || !File.Exists(downloaded))
        {
            throw new ModelPreviewBrowserUnavailableException("Puppeteer failed to download a Chromium executable.");
        }

        return downloaded;
    }
}