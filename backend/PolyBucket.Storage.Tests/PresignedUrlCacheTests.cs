using System;
using System.Threading;
using System.Threading.Tasks;
using Microsoft.Extensions.Caching.Memory;
using Shouldly;

namespace PolyBucket.Storage.Tests;

public class PresignedUrlCacheTests
{
    [Fact(DisplayName = "When the same object key is signed twice, the cache returns the first signature.")]
    public async Task GetOrAddAsync_SameKey_ReturnsCachedSignature()
    {
        // Arrange
        var cache = new MemoryCache(new MemoryCacheOptions());
        var calls = 0;
        Task<string> Sign(CancellationToken _)
        {
            calls++;
            return Task.FromResult($"https://storage.example/a?sig={calls}");
        }

        // Act
        var first = await PresignedUrlCache.GetOrAddAsync(
            cache,
            "fingerprint",
            "models/a.png",
            TimeSpan.FromHours(1),
            Sign,
            CancellationToken.None);
        var second = await PresignedUrlCache.GetOrAddAsync(
            cache,
            "fingerprint",
            "models/a.png",
            TimeSpan.FromHours(1),
            Sign,
            CancellationToken.None);

        // Assert
        second.ShouldBe(first);
        calls.ShouldBe(1);
    }

    [Fact(DisplayName = "When the requested lifetime is shorter than five minutes, the cache keeps the signature for half of that lifetime.")]
    public void Lifetime_ShortExpiry_UsesHalf()
    {
        // Arrange
        var expiry = TimeSpan.FromMinutes(4);

        // Act
        var lifetime = PresignedUrlCache.Lifetime(expiry);

        // Assert
        lifetime.ShouldBe(TimeSpan.FromMinutes(2));
    }
}
