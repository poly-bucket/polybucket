using System.Collections.Generic;
using System.Net;
using System.Net.Http.Json;
using Shouldly;
using Xunit;

namespace PolyBucket.Api.Tests.Features.Plugins.GetOAuthAuthorizationUrl;

[Collection("TestCollection")]
public class GetOAuthAuthorizationUrlIntegrationTests : PluginsIntegrationTest
{
    public GetOAuthAuthorizationUrlIntegrationTests(TestCollectionFixture testFixture) : base(testFixture)
    {
    }

    [Fact(DisplayName = "When the request is unauthenticated, GetOAuthAuthorizationUrl returns Unauthorized.")]
    public async Task GetOAuthAuthorizationUrl_WithoutAuthentication_ReturnsUnauthorized()
    {
        // Arrange
        await ResetStateAsync();
        var client = Factory.CreateClient();

        // Act
        var response = await client.GetAsync("/api/plugins/oauth/authorize/test?redirectUri=https://example.com/cb");

        // Assert
        response.StatusCode.ShouldBe(HttpStatusCode.Unauthorized);
    }

    [Fact(DisplayName = "When the redirect URI is missing, GetOAuthAuthorizationUrl returns BadRequest.")]
    public async Task GetOAuthAuthorizationUrl_MissingRedirect_ReturnsBadRequest()
    {
        // Arrange
        await ResetStateAsync();
        using var client = await UserClient("oauth-url-blank@test.com");

        // Act
        var response = await client.GetAsync("/api/plugins/oauth/authorize/discord");

        // Assert
        response.StatusCode.ShouldBe(HttpStatusCode.BadRequest);
    }

    [Fact(DisplayName = "When the provider is not registered, GetOAuthAuthorizationUrl returns NotFound.")]
    public async Task GetOAuthAuthorizationUrl_UnknownProvider_ReturnsNotFound()
    {
        // Arrange
        await ResetStateAsync();
        using var client = await UserClient("oauth-url-missing@test.com");

        // Act
        var response = await client.GetAsync("/api/plugins/oauth/authorize/missing?redirectUri=https://app.test/cb");

        // Assert
        response.StatusCode.ShouldBe(HttpStatusCode.NotFound);
    }
}
