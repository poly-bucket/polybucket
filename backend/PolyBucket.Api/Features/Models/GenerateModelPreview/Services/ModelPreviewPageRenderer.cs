using System.Text.Json;
using Microsoft.Extensions.Options;
using PolyBucket.Api.Features.Models.GenerateModelPreview.Domain;
using PuppeteerSharp;

namespace PolyBucket.Api.Features.Models.GenerateModelPreview.Services;

public sealed class ModelPreviewPageRenderer(
    ModelPreviewAssetLocator assetLocator,
    IOptions<ModelPreviewOptions> options)
{
    private readonly ModelPreviewOptions _options = options.Value;

    public async Task<byte[]> CapturePreviewAsync(
        IBrowser browser,
        string modelFileUrl,
        string fileType,
        PreviewGenerationSettings settings,
        CancellationToken cancellationToken)
    {
        var shellPath = assetLocator.ResolveShellPath();
        var shellUri = new Uri(shellPath).AbsoluteUri;
        var timeoutMs = Math.Max(5, _options.PageTimeoutSeconds) * 1000;

        var config = new
        {
            modelUrl = modelFileUrl,
            fileExtension = fileType,
            settings.Width,
            settings.Height,
            settings.BackgroundColor,
            settings.ModelColor,
            settings.Metalness,
            settings.Roughness,
            settings.AutoRotate,
            settings.CameraDistance,
            settings.LightIntensity,
            settings.LightColor,
            viewMode = settings.ViewMode
        };
        var configJson = JsonSerializer.Serialize(config);

        await using var page = await browser.NewPageAsync();
        await page.SetViewportAsync(new ViewPortOptions
        {
            Width = settings.Width,
            Height = settings.Height,
            DeviceScaleFactor = 1
        });

        await page.EvaluateFunctionOnNewDocumentAsync(
            @"configJson => {
                window.__POLYBUCKET_PREVIEW__ = JSON.parse(configJson);
            }",
            configJson);

        await page.GoToAsync(shellUri, new NavigationOptions
        {
            WaitUntil = [WaitUntilNavigation.DOMContentLoaded],
            Timeout = timeoutMs
        });

        await page.WaitForSelectorAsync("#model-container", new WaitForSelectorOptions { Timeout = timeoutMs });

        await page.WaitForFunctionAsync(
            "() => window.modelLoaded === true || typeof window.modelLoadError === 'string'",
            new WaitForFunctionOptions { Timeout = timeoutMs });

        var loadError = await page.EvaluateFunctionAsync<string?>(
            "() => typeof window.modelLoadError === 'string' ? window.modelLoadError : null");
        if (!string.IsNullOrWhiteSpace(loadError))
        {
            throw new InvalidOperationException(loadError);
        }

        var loaded = await page.EvaluateFunctionAsync<bool>("() => window.modelLoaded === true");
        if (!loaded)
        {
            throw new InvalidOperationException("Preview renderer did not report modelLoaded.");
        }

        await Task.Delay(2000, cancellationToken);

        return await page.ScreenshotDataAsync(new ScreenshotOptions
        {
            Type = ScreenshotType.Png,
            FullPage = false
        });
    }
}