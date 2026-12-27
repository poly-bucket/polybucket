namespace PolyBucket.Api.Features.Models.GenerateModelPreview.Services;

public interface IModelPreviewRenderGate
{
    Task<IDisposable> AcquireAsync(CancellationToken cancellationToken = default);
}