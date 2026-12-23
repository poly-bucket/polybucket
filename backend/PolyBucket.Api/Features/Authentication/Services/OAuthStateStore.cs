using System.Security.Cryptography;
using System.Text;
using Microsoft.Extensions.Caching.Memory;

namespace PolyBucket.Api.Features.Authentication.Services;

public sealed class OAuthStateStore(IMemoryCache cache) : IOAuthStateStore
{
    private static readonly TimeSpan StateLifetime = TimeSpan.FromMinutes(10);
    private const string CacheKeyPrefix = "oauth:state:";

    public string CreateState(string provider)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(provider);
        var state = Convert.ToBase64String(RandomNumberGenerator.GetBytes(32));
        cache.Set(
            CacheKeyPrefix + state,
            provider.Trim(),
            new MemoryCacheEntryOptions { AbsoluteExpirationRelativeToNow = StateLifetime });
        return state;
    }

    public bool TryConsumeState(string provider, string state)
    {
        if (string.IsNullOrWhiteSpace(provider) || string.IsNullOrWhiteSpace(state))
        {
            return false;
        }

        var key = CacheKeyPrefix + state;
        if (!cache.TryGetValue(key, out string? storedProvider) || storedProvider == null)
        {
            return false;
        }

        cache.Remove(key);

        return FixedTimeEquals(provider.Trim(), storedProvider);
    }

    private static bool FixedTimeEquals(string left, string right)
    {
        var leftBytes = Encoding.UTF8.GetBytes(left);
        var rightBytes = Encoding.UTF8.GetBytes(right);
        return leftBytes.Length == rightBytes.Length
            && CryptographicOperations.FixedTimeEquals(leftBytes, rightBytes);
    }
}