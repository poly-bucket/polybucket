using Microsoft.Extensions.Options;
using PolyBucket.Api.Settings;

namespace PolyBucket.Api.Features.Models.DownloadModel.Domain;

public sealed class ModelDownloadZipBuildGate(IOptions<ModelDownloadSettings> options) : IModelDownloadZipBuildGate
{
    private readonly ModelDownloadSettings _settings = options.Value;
    private readonly SemaphoreSlim _semaphore = new(
        Math.Max(1, options.Value.MaxConcurrentZipBuilds),
        Math.Max(1, options.Value.MaxConcurrentZipBuilds));

    public async ValueTask<bool> TryAcquireAsync(CancellationToken cancellationToken)
    {
        var timeout = TimeSpan.FromSeconds(Math.Max(1, _settings.ZipBuildAcquireTimeoutSeconds));
        return await _semaphore.WaitAsync(timeout, cancellationToken);
    }

    public void Release() => _semaphore.Release();
}