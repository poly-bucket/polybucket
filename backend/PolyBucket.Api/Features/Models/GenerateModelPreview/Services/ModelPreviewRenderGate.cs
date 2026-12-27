using Microsoft.Extensions.Options;
using PolyBucket.Api.Features.Models.GenerateModelPreview.Domain;

namespace PolyBucket.Api.Features.Models.GenerateModelPreview.Services;

public sealed class ModelPreviewRenderGate(IOptions<ModelPreviewOptions> options) : IModelPreviewRenderGate
{
    private readonly SemaphoreSlim _semaphore = new(
        Math.Max(1, options.Value.MaxConcurrentRenders),
        Math.Max(1, options.Value.MaxConcurrentRenders));
    private readonly TimeSpan _acquireTimeout = TimeSpan.FromSeconds(
        Math.Max(1, options.Value.RenderAcquireTimeoutSeconds));

    public async Task<IDisposable> AcquireAsync(CancellationToken cancellationToken = default)
    {
        if (!await _semaphore.WaitAsync(_acquireTimeout, cancellationToken))
        {
            throw new TimeoutException("Timed out waiting for an available model preview render slot.");
        }

        return new ReleaseHandle(_semaphore);
    }

    private sealed class ReleaseHandle(SemaphoreSlim semaphore) : IDisposable
    {
        private int _released;

        public void Dispose()
        {
            if (Interlocked.Exchange(ref _released, 1) == 0)
            {
                semaphore.Release();
            }
        }
    }
}