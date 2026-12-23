using PolyBucket.Api.Settings;
using Shouldly;
using Xunit;

namespace PolyBucket.Api.Tests.Settings;

public class McpSettingsNormalizerTests
{
    [Fact(DisplayName = "TryParseAllowedHost accepts a bare hostname.")]
    public void TryParseAllowedHost_BareHostname_Succeeds()
    {
        // Arrange
        // Act
        var ok = McpSettingsNormalizer.TryParseAllowedHost("models.example.com", out var host, out var error);

        // Assert
        ok.ShouldBeTrue();
        host.ShouldBe("models.example.com");
        error.ShouldBeNull();
    }

    [Fact(DisplayName = "TryParseAllowedHost accepts a host with port.")]
    public void TryParseAllowedHost_HostWithPort_Succeeds()
    {
        // Arrange
        // Act
        var ok = McpSettingsNormalizer.TryParseAllowedHost("models.example.com:8443", out var host, out _);

        // Assert
        ok.ShouldBeTrue();
        host.ShouldBe("models.example.com");
    }

    [Fact(DisplayName = "TryParseAllowedHost accepts an https URL.")]
    public void TryParseAllowedHost_HttpsUrl_Succeeds()
    {
        // Arrange
        // Act
        var ok = McpSettingsNormalizer.TryParseAllowedHost("https://models.example.com/path", out var host, out _);

        // Assert
        ok.ShouldBeTrue();
        host.ShouldBe("models.example.com");
    }

    [Fact(DisplayName = "TryParseAllowedHost rejects wildcard.")]
    public void TryParseAllowedHost_Wildcard_Fails()
    {
        // Arrange
        // Act
        var ok = McpSettingsNormalizer.TryParseAllowedHost("*", out _, out var error);

        // Assert
        ok.ShouldBeFalse();
        error.ShouldNotBeNullOrWhiteSpace();
    }

    [Fact(DisplayName = "TryParseAllowedHost rejects empty values.")]
    public void TryParseAllowedHost_Empty_Fails()
    {
        // Arrange
        // Act
        var ok = McpSettingsNormalizer.TryParseAllowedHost("  ", out _, out var error);

        // Assert
        ok.ShouldBeFalse();
        error.ShouldNotBeNullOrWhiteSpace();
    }

    [Fact(DisplayName = "TryNormalizeCorsOrigin accepts an https origin.")]
    public void TryNormalizeCorsOrigin_Valid_Succeeds()
    {
        // Arrange
        // Act
        var ok = McpSettingsNormalizer.TryNormalizeCorsOrigin("https://client.example.com/", out var origin, out _);

        // Assert
        ok.ShouldBeTrue();
        origin.ShouldBe("https://client.example.com");
    }

    [Fact(DisplayName = "TryNormalizeCorsOrigin rejects relative values.")]
    public void TryNormalizeCorsOrigin_Relative_Fails()
    {
        // Arrange
        // Act
        var ok = McpSettingsNormalizer.TryNormalizeCorsOrigin("/client", out _, out var error);

        // Assert
        ok.ShouldBeFalse();
        error.ShouldNotBeNullOrWhiteSpace();
    }
}