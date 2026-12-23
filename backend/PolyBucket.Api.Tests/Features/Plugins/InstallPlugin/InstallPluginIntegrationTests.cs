using System.Net;
using Shouldly;
using Xunit;

namespace PolyBucket.Api.Tests.Features.Plugins.InstallPlugin;

[Collection("TestCollection")]
public class InstallPluginIntegrationTests : PluginsIntegrationTest
{
    public InstallPluginIntegrationTests(TestCollectionFixture testFixture) : base(testFixture)
    {
    }

    [Fact(DisplayName = "When the request is unauthenticated, InstallPlugin returns Unauthorized.")]
    public async Task InstallPlugin_WithoutAuthentication_ReturnsUnauthorized()
    {
        // Arrange
        await ResetStateAsync();
        var client = Factory.CreateClient();

        // Act
        var response = await client.PostAsync("/api/plugins/install", Json("""{"source":"url","url":"https://example.com"}"""));

        // Assert
        response.StatusCode.ShouldBe(HttpStatusCode.Unauthorized);
    }

    [Fact(DisplayName = "When the caller lacks PLUGIN_INSTALL, InstallPlugin returns Forbidden.")]
    public async Task InstallPlugin_User_ReturnsForbidden()
    {
        // Arrange
        await ResetStateAsync();
        using var client = await UserClient("install-forbidden@test.com");

        // Act
        var response = await client.PostAsync("/api/plugins/install", Json("""{"source":" "}"""));

        // Assert
        response.StatusCode.ShouldBe(HttpStatusCode.Forbidden);
    }

    [Fact(DisplayName = "When PLUGIN_INSTALL is granted and the source is blank, InstallPlugin returns BadRequest.")]
    public async Task InstallPlugin_BlankSource_ReturnsBadRequest()
    {
        // Arrange
        await ResetStateAsync();
        using var client = await ClientWithPermission("install-blank@test.com", "plugin.install");

        // Act
        var response = await client.PostAsync("/api/plugins/install", Json("""{"source":" "}"""));

        // Assert
        response.StatusCode.ShouldBe(HttpStatusCode.BadRequest);
    }

    [Fact(DisplayName = "When PLUGIN_INSTALL is granted and the source is not supported, InstallPlugin returns BadRequest.")]
    public async Task InstallPlugin_BadSource_ReturnsBadRequest()
    {
        // Arrange
        await ResetStateAsync();
        using var client = await ClientWithPermission("install-bad@test.com", "plugin.install");

        // Act
        var response = await client.PostAsync("/api/plugins/install", Json("""{"source":"ftp"}"""));

        // Assert
        response.StatusCode.ShouldBe(HttpStatusCode.BadRequest);
    }

    [Fact(DisplayName = "When PLUGIN_INSTALL is granted and the GitHub URL host is untrusted, InstallPlugin returns BadRequest.")]
    public async Task InstallPlugin_UntrustedHost_ReturnsBadRequest()
    {
        // Arrange
        await ResetStateAsync();
        using var client = await ClientWithPermission("install-untrusted@test.com", "plugin.install");

        // Act
        var response = await client.PostAsync(
            "/api/plugins/install",
            Json("""{"source":"github","url":"https://evil.com/github.com/owner/repo"}"""));

        // Assert
        response.StatusCode.ShouldBe(HttpStatusCode.BadRequest);
    }
}