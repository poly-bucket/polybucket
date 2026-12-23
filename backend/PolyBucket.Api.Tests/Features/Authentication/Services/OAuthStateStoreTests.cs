using Microsoft.Extensions.Caching.Memory;
using PolyBucket.Api.Features.Authentication.Services;
using Shouldly;
using Xunit;

namespace PolyBucket.Api.Tests.Features.Authentication.Services;

public class OAuthStateStoreTests
{
    [Fact(DisplayName = "When state is consumed once, a second consume fails.")]
    public void TryConsumeState_SecondAttempt_ReturnsFalse()
    {
        // Arrange
        var store = new OAuthStateStore(new MemoryCache(new MemoryCacheOptions()));
        var state = store.CreateState("google");

        // Act
        var first = store.TryConsumeState("google", state);
        var second = store.TryConsumeState("google", state);

        // Assert
        first.ShouldBeTrue();
        second.ShouldBeFalse();
    }

    [Fact(DisplayName = "When the provider does not match, consume returns false.")]
    public void TryConsumeState_ProviderMismatch_ReturnsFalse()
    {
        // Arrange
        var store = new OAuthStateStore(new MemoryCache(new MemoryCacheOptions()));
        var state = store.CreateState("google");

        // Act
        var result = store.TryConsumeState("github", state);

        // Assert
        result.ShouldBeFalse();
    }
}