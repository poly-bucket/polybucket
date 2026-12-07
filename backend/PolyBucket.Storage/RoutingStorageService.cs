using Microsoft.Extensions.Caching.Memory;
using Microsoft.Extensions.Logging;

namespace PolyBucket.Storage;

public sealed class RoutingStorageService(
    IStorageSettingsResolver settingsResolver,
    IMemoryCache cache,
    ILogger<RoutingStorageService> logger) : IStorageService
{
    private readonly IStorageSettingsResolver _settingsResolver = settingsResolver;
    private readonly IMemoryCache _cache = cache;
    private readonly ILogger<RoutingStorageService> _logger = logger;
    private readonly object _gate = new();
    private string? _cacheFingerprint;
    private IStorageService _inner = UnavailableStorageService.Instance;

    public async Task<string> UploadAsync(string objectName, Stream data, string contentType, CancellationToken cancellationToken = default)
    {
        var (service, _) = await GetInnerAsync(cancellationToken).ConfigureAwait(false);
        return await service.UploadAsync(objectName, data, contentType, cancellationToken).ConfigureAwait(false);
    }

    public async Task<Stream> DownloadAsync(string objectName, CancellationToken cancellationToken = default)
    {
        var (service, _) = await GetInnerAsync(cancellationToken).ConfigureAwait(false);
        return await service.DownloadAsync(objectName, cancellationToken).ConfigureAwait(false);
    }

    public async Task DeleteAsync(string objectName, CancellationToken cancellationToken = default)
    {
        var (service, _) = await GetInnerAsync(cancellationToken).ConfigureAwait(false);
        await service.DeleteAsync(objectName, cancellationToken).ConfigureAwait(false);
    }

    public async Task<string> GetPresignedUrlAsync(string objectName, TimeSpan expiry, CancellationToken cancellationToken = default)
    {
        if (IsAbsoluteHttpUrl(objectName))
        {
            return objectName;
        }

        if (expiry <= TimeSpan.Zero)
        {
            expiry = TimeSpan.FromSeconds(1);
        }

        var (service, fingerprint) = await GetInnerAsync(cancellationToken).ConfigureAwait(false);
        return await PresignedUrlCache.GetOrAddAsync(
            _cache,
            fingerprint,
            objectName,
            expiry,
            token => service.GetPresignedUrlAsync(objectName, expiry, token),
            cancellationToken).ConfigureAwait(false);
    }

    private static bool IsAbsoluteHttpUrl(string value) =>
        value.StartsWith("http://", StringComparison.OrdinalIgnoreCase)
        || value.StartsWith("https://", StringComparison.OrdinalIgnoreCase);

    private async Task<(IStorageService Service, string Fingerprint)> GetInnerAsync(CancellationToken cancellationToken)
    {
        var settings = await _settingsResolver.GetEffectiveSettingsAsync(cancellationToken).ConfigureAwait(false);
        var fingerprint = settings.ConfigFingerprint;
        if (!settings.IsConfigured)
        {
            return (UnavailableStorageService.Instance, fingerprint);
        }

        lock (_gate)
        {
            if (_cacheFingerprint == fingerprint)
            {
                return (_inner, fingerprint);
            }

            var errors = settings.GetValidationErrors();
            if (errors.Count > 0)
            {
                _logger.LogWarning("Effective storage settings are incomplete: {Errors}", string.Join("; ", errors));
                _inner = UnavailableStorageService.Instance;
                _cacheFingerprint = fingerprint;
                return (_inner, fingerprint);
            }

            if (!StorageProviderIds.IsSupported(settings.Provider))
            {
                _logger.LogWarning("Storage provider {Provider} is not supported at runtime.", settings.Provider);
                _inner = UnavailableStorageService.Instance;
                _cacheFingerprint = fingerprint;
                return (_inner, fingerprint);
            }

            _inner = new MinioStorageService(settings.ToStorageSettings());
            _cacheFingerprint = fingerprint;
            return (_inner, fingerprint);
        }
    }
}
