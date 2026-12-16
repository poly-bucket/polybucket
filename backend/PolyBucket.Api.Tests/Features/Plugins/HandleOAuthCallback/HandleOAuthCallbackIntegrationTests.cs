using System.Collections.Generic;
using System.Collections.Generic;
using System.Net;
using System.Net.Http.Json;
using Shouldly;
using Xunit;

namespace PolyBucket.Api.Tests.Features.Plugins.HandleOAuthCallback;

[Collection("TestCollection")]
public class HandleOAuthCallbackIntegrationTests : PluginsIntegrationTest
{
    public HandleOAuthCallbackIntegrationTests(TestCollectionFixture testFixture) : base(testFixture)
    {
    }

    [Fact(DisplayName = "When the request is unauthenticated, HandleOAuthCallback returns Unauthorized.")]
    public async Task HandleOAuthCallback_WithoutAuthentication_ReturnsUnauthorized()
    {
        // Arrange
        await ResetStateAsync();
        var client = Factory.CreateClient();

        // Act
        var response = await client.PostAsJsonAsync("/api/plugins/oauth/callback/test", new { code = "c", redirectUri = "https://example.com/cb" });

        // Assert
        response.StatusCode.ShouldBe(HttpStatusCode.Unauthorized);
    }

    [Fact(DisplayName = "When the authorization code is blank, HandleOAuthCallback returns BadRequest.")]
    public async Task HandleOAuthCallback_BlankCode_ReturnsBadRequest()
    {
        // Arrange
        await ResetStateAsync();
        using var client = await UserClient("oauth-callback-blank@test.com");

        // Act
        var response = await client.PostAsync("/api/plugins/oauth/callback/discord", Json("""{"code":" ","redirectUri":"https://app.test/cb"}"""));

        // Assert
        response.StatusCode.ShouldBe(HttpStatusCode.BadRequest);
        (await response.Content.ReadAsStringAsync()).ShouldNotContain("clientSecret");
    }

    [Fact(DisplayName = "When the provider is not registered, HandleOAuthCallback returns NotFound.")]
    public async Task HandleOAuthCallback_UnknownProvider_ReturnsNotFound()
    {
        // Arrange
        await ResetStateAsync();
        using var client = await UserClient("oauth-callback-missing@test.com");

        // Act
        var response = await client.PostAsync("/api/plugins/oauth/callback/missing", Json("""{"code":"code","redirectUri":"https://app.test/cb"}"""));

        // Assert
        response.StatusCode.ShouldBe(HttpStatusCode.NotFound);
    }
}
