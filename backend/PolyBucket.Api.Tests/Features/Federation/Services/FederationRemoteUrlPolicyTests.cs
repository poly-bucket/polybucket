using PolyBucket.Api.Features.Federation.Services;
using Shouldly;
using Xunit;

namespace PolyBucket.Api.Tests.Features.Federation.Services;

public class FederationRemoteUrlPolicyTests
{
    private readonly FederationRemoteUrlPolicy _policy = new();

    [Fact(DisplayName = "Loopback HTTPS URLs are rejected.")]
    public void IsAllowed_Loopback_ReturnsFalse()
    {
        // Arrange
        var uri = new Uri("https://127.0.0.1");

        // Act
        var allowed = _policy.IsAllowed(uri);

        // Assert
        allowed.ShouldBeFalse();
    }

    [Fact(DisplayName = "Private IPv4 HTTPS URLs are rejected.")]
    public void IsAllowed_PrivateIpv4_ReturnsFalse()
    {
        // Arrange
        var uri = new Uri("https://10.0.0.8");

        // Act
        var allowed = _policy.IsAllowed(uri);

        // Assert
        allowed.ShouldBeFalse();
    }

    [Fact(DisplayName = "Public HTTPS URLs are accepted.")]
    public void IsAllowed_PublicHttps_ReturnsTrue()
    {
        // Arrange
        var uri = new Uri("https://peer.example.com");

        // Act
        var allowed = _policy.IsAllowed(uri);

        // Assert
        allowed.ShouldBeTrue();
    }

    [Fact(DisplayName = "HTTP URLs are rejected.")]
    public void IsAllowed_Http_ReturnsFalse()
    {
        // Arrange
        var uri = new Uri("http://peer.example.com");

        // Act
        var allowed = _policy.IsAllowed(uri);

        // Assert
        allowed.ShouldBeFalse();
    }
}