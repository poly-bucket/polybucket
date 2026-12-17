using System.Net;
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

    [Theory(DisplayName = "Internal IPv4 and IPv6 literals are rejected.")]
    [InlineData("https://0.0.0.0")]
    [InlineData("https://172.16.0.1")]
    [InlineData("https://172.31.255.254")]
    [InlineData("https://192.168.1.10")]
    [InlineData("https://169.254.169.254")]
    [InlineData("https://100.64.0.1")]
    [InlineData("https://198.18.0.1")]
    [InlineData("https://224.0.0.1")]
    [InlineData("https://255.255.255.255")]
    [InlineData("https://[::1]")]
    [InlineData("https://[::]")]
    [InlineData("https://[fe80::1]")]
    [InlineData("https://[fc00::1]")]
    [InlineData("https://[fd12:3456:789a::1]")]
    [InlineData("https://[ff02::1]")]
    [InlineData("https://[::ffff:127.0.0.1]")]
    [InlineData("https://[::ffff:10.0.0.8]")]
    public void IsAllowed_InternalAddressLiteral_ReturnsFalse(string url)
    {
        // Arrange
        var uri = new Uri(url);

        // Act
        var allowed = _policy.IsAllowed(uri);

        // Assert
        allowed.ShouldBeFalse();
    }

    [Theory(DisplayName = "Internal host names are rejected.")]
    [InlineData("https://localhost")]
    [InlineData("https://LOCALHOST:8443")]
    [InlineData("https://app.localhost")]
    [InlineData("https://nas.local")]
    [InlineData("https://db.internal")]
    [InlineData("https://host.localdomain")]
    public void IsAllowed_InternalHostName_ReturnsFalse(string url)
    {
        // Arrange
        var uri = new Uri(url);

        // Act
        var allowed = _policy.IsAllowed(uri);

        // Assert
        allowed.ShouldBeFalse();
    }

    [Theory(DisplayName = "Public address literals and host names are accepted.")]
    [InlineData("https://8.8.8.8")]
    [InlineData("https://172.32.0.1")]
    [InlineData("https://100.128.0.1")]
    [InlineData("https://[2606:4700:4700::1111]")]
    [InlineData("https://peer.example.com:8443/path")]
    public void IsAllowed_PublicTarget_ReturnsTrue(string url)
    {
        // Arrange
        var uri = new Uri(url);

        // Act
        var allowed = _policy.IsAllowed(uri);

        // Assert
        allowed.ShouldBeTrue();
    }

    [Theory(DisplayName = "With private hosts allowed, internal HTTPS URLs are accepted.")]
    [InlineData("https://127.0.0.1")]
    [InlineData("https://localhost")]
    [InlineData("https://10.0.0.8")]
    [InlineData("https://[::1]")]
    [InlineData("https://nas.local")]
    public void IsAllowed_PrivateHostsAllowed_ReturnsTrue(string url)
    {
        // Arrange
        var policy = new FederationRemoteUrlPolicy(allowPrivateHosts: true);
        var uri = new Uri(url);

        // Act
        var allowed = policy.IsAllowed(uri);

        // Assert
        allowed.ShouldBeTrue();
    }

    [Fact(DisplayName = "With private hosts allowed, HTTP URLs are still rejected.")]
    public void IsAllowed_PrivateHostsAllowedWithHttp_ReturnsFalse()
    {
        // Arrange
        var policy = new FederationRemoteUrlPolicy(allowPrivateHosts: true);
        var uri = new Uri("http://127.0.0.1");

        // Act
        var allowed = policy.IsAllowed(uri);

        // Assert
        allowed.ShouldBeFalse();
    }

    [Fact(DisplayName = "The default policy does not allow private hosts.")]
    public void AllowPrivateHosts_Default_IsFalse()
    {
        // Arrange
        var policy = new FederationRemoteUrlPolicy();

        // Act
        var allowPrivateHosts = policy.AllowPrivateHosts;

        // Assert
        allowPrivateHosts.ShouldBeFalse();
    }

    [Theory(DisplayName = "Resolved internal addresses are rejected by default.")]
    [InlineData("127.0.0.1")]
    [InlineData("10.1.2.3")]
    [InlineData("169.254.169.254")]
    [InlineData("::1")]
    [InlineData("fd00::1")]
    [InlineData("::ffff:192.168.0.5")]
    public void IsAddressAllowed_InternalAddress_ReturnsFalse(string address)
    {
        // Arrange
        var ip = IPAddress.Parse(address);

        // Act
        var allowed = _policy.IsAddressAllowed(ip);

        // Assert
        allowed.ShouldBeFalse();
    }

    [Theory(DisplayName = "Resolved public addresses are accepted.")]
    [InlineData("93.184.216.34")]
    [InlineData("2606:2800:220:1:248:1893:25c8:1946")]
    public void IsAddressAllowed_PublicAddress_ReturnsTrue(string address)
    {
        // Arrange
        var ip = IPAddress.Parse(address);

        // Act
        var allowed = _policy.IsAddressAllowed(ip);

        // Assert
        allowed.ShouldBeTrue();
    }

    [Fact(DisplayName = "With private hosts allowed, resolved internal addresses are accepted.")]
    public void IsAddressAllowed_PrivateHostsAllowed_ReturnsTrue()
    {
        // Arrange
        var policy = new FederationRemoteUrlPolicy(allowPrivateHosts: true);

        // Act
        var allowed = policy.IsAddressAllowed(IPAddress.Loopback);

        // Assert
        allowed.ShouldBeTrue();
    }
}
