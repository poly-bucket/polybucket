using Microsoft.Extensions.Options;
using PolyBucket.Api.Features.Models.GenerateModelPreview.Domain;
using PolyBucket.Api.Features.Models.GenerateModelPreview.Services;
using Shouldly;
using Xunit;

namespace PolyBucket.Api.Tests.Features.Models.GenerateModelPreview;

public class ModelPreviewBrowserResolverTests
{
    [Fact]
    public async Task ResolveExecutablePath_WhenDownloadDisabledAndNoPathConfigured_Throws()
    {
        var resolver = CreateResolver(new ModelPreviewOptions { AllowRuntimeBrowserDownload = false });

        await Should.ThrowAsync<ModelPreviewBrowserUnavailableException>(
            () => resolver.ResolveExecutablePathAsync());
    }

    [Fact]
    public async Task ResolveExecutablePath_WhenConfiguredPathExists_ReturnsPath()
    {
        var expected = Environment.ProcessPath ?? throw new InvalidOperationException("Process path required");
        var resolver = CreateResolver(new ModelPreviewOptions { BrowserExecutablePath = expected });

        var path = await resolver.ResolveExecutablePathAsync();

        path.ShouldBe(expected);
    }

    private static ModelPreviewBrowserResolver CreateResolver(ModelPreviewOptions options) =>
        new(Options.Create(options));
}