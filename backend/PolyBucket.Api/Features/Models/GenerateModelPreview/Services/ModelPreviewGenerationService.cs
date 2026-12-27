using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;
using PolyBucket.Database.Entities.Models;
using PolyBucket.Api.Features.Models.GenerateModelPreview.Domain;
using PuppeteerSharp;
using SixLabors.ImageSharp;
using SixLabors.ImageSharp.Formats.Png;
using SixLabors.ImageSharp.Processing;

namespace PolyBucket.Api.Features.Models.GenerateModelPreview.Services;

public class ModelPreviewGenerationService : IModelPreviewGenerationService
{
    private readonly IStorageService _storageService;
    private readonly ILogger<ModelPreviewGenerationService> _logger;
    private readonly IModelPreviewBrowserResolver _browserResolver;
    private readonly IModelPreviewRenderGate _renderGate;
    private readonly ModelPreviewPageRenderer _pageRenderer;
    private readonly string[] _supportedFormats = { ".stl", ".obj", ".fbx", ".gltf", ".glb", ".ply", ".3mf", ".step", ".stp" };

    public ModelPreviewGenerationService(
        IStorageService storageService,
        IOptions<ModelPreviewOptions> options,
        ILogger<ModelPreviewGenerationService> logger,
        IModelPreviewBrowserResolver browserResolver,
        IModelPreviewRenderGate renderGate,
        ModelPreviewPageRenderer pageRenderer)
    {
        _storageService = storageService;
        _logger = logger;
        _browserResolver = browserResolver;
        _renderGate = renderGate;
        _pageRenderer = pageRenderer;
        _ = options.Value;
    }

    public Task<bool> IsSupportedFileTypeAsync(string fileType)
    {
        var extension = fileType.ToLowerInvariant();
        if (!extension.StartsWith("."))
        {
            extension = "." + extension;
        }

        return Task.FromResult(Array.Exists(_supportedFormats, format => format.Equals(extension, StringComparison.OrdinalIgnoreCase)));
    }

    public async Task<ModelPreview> GeneratePreviewAsync(
        Guid modelId,
        string modelFileUrl,
        string fileType,
        string size,
        PreviewGenerationSettings settings,
        CancellationToken cancellationToken = default)
    {
        _logger.LogInformation("Starting preview generation for model {ModelId} with size {Size}", modelId, size);

        try
        {
            using var gateHandle = await _renderGate.AcquireAsync(cancellationToken);
            var executablePath = await _browserResolver.ResolveExecutablePathAsync(cancellationToken);

            await using var browser = await Puppeteer.LaunchAsync(new LaunchOptions
            {
                Headless = true,
                ExecutablePath = executablePath,
                Args = ["--no-sandbox", "--disable-setuid-sandbox", "--disable-dev-shm-usage"]
            });

            var screenshotBytes = await _pageRenderer.CapturePreviewAsync(
                browser,
                modelFileUrl,
                fileType,
                settings,
                cancellationToken);

            var processedImage = await ProcessImageAsync(screenshotBytes, size, cancellationToken);

            var objectKey = $"previews/{modelId}/{size}_{Guid.NewGuid()}.png";
            using var imageStream = new MemoryStream(processedImage);
            await _storageService.UploadAsync(objectKey, imageStream, "image/png", cancellationToken);

            var previewUrl = await _storageService.GetPresignedUrlAsync(objectKey, TimeSpan.FromHours(24), cancellationToken);

            _logger.LogInformation("Preview generation completed for model {ModelId} with size {Size}", modelId, size);

            return new ModelPreview
            {
                Id = Guid.NewGuid(),
                ModelId = modelId,
                Size = size,
                PreviewUrl = previewUrl,
                StorageKey = objectKey,
                Status = PreviewStatus.Completed,
                GeneratedAt = DateTime.UtcNow,
                Width = settings.Width,
                Height = settings.Height,
                FileSizeBytes = processedImage.Length
            };
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error generating preview for model {ModelId} with size {Size}", modelId, size);

            return new ModelPreview
            {
                Id = Guid.NewGuid(),
                ModelId = modelId,
                Size = size,
                Status = PreviewStatus.Failed,
                ErrorMessage = ex.Message,
                GeneratedAt = DateTime.UtcNow
            };
        }
    }

    private static async Task<byte[]> ProcessImageAsync(byte[] originalImage, string size, CancellationToken cancellationToken)
    {
        using var inputStream = new MemoryStream(originalImage);
        using var image = await Image.LoadAsync(inputStream, cancellationToken);

        var targetWidth = size switch
        {
            "thumbnail" => 300,
            "medium" => 600,
            "large" => 1200,
            _ => 800
        };

        var targetHeight = (int)(targetWidth * (double)image.Height / image.Width);

        image.Mutate(x => x.Resize(targetWidth, targetHeight));

        using var outputStream = new MemoryStream();
        await image.SaveAsync(outputStream, new PngEncoder(), cancellationToken);
        return outputStream.ToArray();
    }
}