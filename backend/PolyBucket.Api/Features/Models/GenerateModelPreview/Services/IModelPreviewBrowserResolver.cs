namespace PolyBucket.Api.Features.Models.GenerateModelPreview.Services;

public interface IModelPreviewBrowserResolver
{
    Task<string> ResolveExecutablePathAsync(CancellationToken cancellationToken = default);
}