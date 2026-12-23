using PolyBucket.Api.Features.Plugins.Services;
using Shouldly;
using Xunit;

namespace PolyBucket.Api.Tests.Features.Plugins.Services;

public class PluginRepositoryArchiveHelperTests
{
    private static readonly string[] DefaultTrustedHosts = ["github.com", "www.github.com"];

    [Fact(DisplayName = "When the repository URL is a trusted GitHub URL, TryBuildGitArchiveUrl succeeds.")]
    public void TryBuildGitArchiveUrl_TrustedGitHub_ReturnsArchiveUrl()
    {
        // Arrange
        const string repositoryUrl = "https://github.com/poly-bucket/polybucket";

        // Act
        var ok = PluginRepositoryArchiveHelper.TryBuildGitArchiveUrl(
            repositoryUrl,
            "main",
            DefaultTrustedHosts,
            out var archiveUrl,
            out var error);

        // Assert
        ok.ShouldBeTrue(error);
        archiveUrl.ShouldBe("https://github.com/poly-bucket/polybucket/archive/refs/heads/main.zip");
    }

    [Fact(DisplayName = "When the host embeds github.com as a path segment, TryBuildGitArchiveUrl fails.")]
    public void TryBuildGitArchiveUrl_SubstringHostSpoof_Fails()
    {
        // Arrange
        const string repositoryUrl = "https://evil.com/github.com/owner/repo";

        // Act
        var ok = PluginRepositoryArchiveHelper.TryBuildGitArchiveUrl(
            repositoryUrl,
            "main",
            DefaultTrustedHosts,
            out _,
            out var error);

        // Assert
        ok.ShouldBeFalse();
        error.ShouldContain("trusted");
    }

    [Fact(DisplayName = "When the scheme is not https, TryBuildGitArchiveUrl fails.")]
    public void TryBuildGitArchiveUrl_NonHttps_Fails()
    {
        // Arrange
        const string repositoryUrl = "http://github.com/owner/repo";

        // Act
        var ok = PluginRepositoryArchiveHelper.TryBuildGitArchiveUrl(
            repositoryUrl,
            "main",
            DefaultTrustedHosts,
            out _,
            out var error);

        // Assert
        ok.ShouldBeFalse();
        error.ShouldContain("https");
    }

    [Fact(DisplayName = "When the host is an IP literal, TryBuildGitArchiveUrl fails.")]
    public void TryBuildGitArchiveUrl_IpHost_Fails()
    {
        // Arrange
        const string repositoryUrl = "https://127.0.0.1/owner/repo";

        // Act
        var ok = PluginRepositoryArchiveHelper.TryBuildGitArchiveUrl(
            repositoryUrl,
            "main",
            DefaultTrustedHosts,
            out _,
            out var error);

        // Assert
        ok.ShouldBeFalse();
        error.ShouldContain("trusted");
    }

    [Fact(DisplayName = "When the branch name is invalid, TryBuildGitArchiveUrl fails.")]
    public void TryBuildGitArchiveUrl_InvalidBranch_Fails()
    {
        // Arrange
        const string repositoryUrl = "https://github.com/owner/repo";

        // Act
        var ok = PluginRepositoryArchiveHelper.TryBuildGitArchiveUrl(
            repositoryUrl,
            "../main",
            DefaultTrustedHosts,
            out _,
            out var error);

        // Assert
        ok.ShouldBeFalse();
        error.ShouldContain("branch");
    }
}