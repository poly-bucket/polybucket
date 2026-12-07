using Microsoft.Extensions.Caching.Memory;

namespace PolyBucket.Storage;

internal static class PresignedUrlCache
{
    public static string Key(string fingerprint, string objectName, TimeSpan expiry) =>
        $"{fingerprint}\n{objectName}\n{(long)expiry.TotalSeconds}";

    public static TimeSpan Lifetime(TimeSpan expiry)
    {
        var margin = TimeSpan.FromMinutes(5);
        if (expiry <= margin)
        {
            return TimeSpan.FromTicks(Math.Max(1, expiry.Ticks / 2));
        }

        return expiry - margin;
    }

    public static async Task<string> GetOrAddAsync(
        IMemoryCache cache,
        string fingerprint,
        string objectName,
        TimeSpan expiry,
        Func<CancellationToken, Task<string>> sign,
        CancellationToken cancellationToken)
    {
        var key = Key(fingerprint, objectName, expiry);
        if (cache.TryGetValue(key, out string? cached) && !string.IsNullOrEmpty(cached))
        {
            return cached;
        }

        var signed = await sign(cancellationToken).ConfigureAwait(false);
        cache.Set(key, signed, Lifetime(expiry));
        return signed;
    }
}
