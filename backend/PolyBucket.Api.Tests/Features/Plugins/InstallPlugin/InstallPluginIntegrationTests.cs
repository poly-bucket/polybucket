using System.Collections.Generic;
using System.Collections.Generic;
using System.Net;
using System.Net.Http.Json;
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
        var response = await client.PostAsJsonAsync("/api/plugins/install", new { source = "url", url = "https://example.com" });

        // Assert
        response.StatusCode.ShouldBe(HttpStatusCode.Unauthorized);
    }

    [Fact(DisplayName = "When the source is blank, an authenticated InstallPlugin returns BadRequest.")]
    public async Task InstallPlugin_BlankSource_ReturnsBadRequest()
    {
        // Arrange
        await ResetStateAsync();
        using var client = await UserClient("install-blank@test.com");

        // Act
        var response = await client.PostAsync("/api/plugins/install", Json("""{"source":" "}"""));

        // Assert
        response.StatusCode.ShouldBe(HttpStatusCode.BadRequest);
    }

    [Fact(DisplayName = "When the source is not supported, an authenticated InstallPlugin returns BadRequest.")]
    public async Task InstallPlugin_BadSource_ReturnsBadRequest()
    {
        // Arrange
        await ResetStateAsync();
        using var client = await UserClient("install-bad@test.com");

        // Act
        var response = await client.PostAsync("/api/plugins/install", Json("""{"source":"ftp"}"""));

        // Assert
        response.StatusCode.ShouldBe(HttpStatusCode.BadRequest);
    }
}
