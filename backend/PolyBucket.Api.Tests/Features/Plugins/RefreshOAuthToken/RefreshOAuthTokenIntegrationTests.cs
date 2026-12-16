using System.Collections.Generic;
using System.Collections.Generic;
using System.Net;
using System.Net.Http.Json;
using Shouldly;
using Xunit;

namespace PolyBucket.Api.Tests.Features.Plugins.RefreshOAuthToken;

[Collection("TestCollection")]
public class RefreshOAuthTokenIntegrationTests : PluginsIntegrationTest
{
    public RefreshOAuthTokenIntegrationTests(TestCollectionFixture testFixture) : base(testFixture)
    {
    }

    [Fact(DisplayName = "When the request is unauthenticated, RefreshOAuthToken returns Unauthorized.")]
    public async Task RefreshOAuthToken_WithoutAuthentication_ReturnsUnauthorized()
    {
        // Arrange
        await ResetStateAsync();
        var client = Factory.CreateClient();

        // Act
        var response = await client.PostAsJsonAsync("/api/plugins/oauth/refresh/test", new { refreshToken = "r" });

        // Assert
        response.StatusCode.ShouldBe(HttpStatusCode.Unauthorized);
    }

    [Fact(DisplayName = "When the refresh token is blank, RefreshOAuthToken returns BadRequest.")]
    public async Task RefreshOAuthToken_BlankToken_ReturnsBadRequest()
    {
        // Arrange
        await ResetStateAsync();
        using var client = await UserClient("oauth-refresh-blank@test.com");

        // Act
        var response = await client.PostAsync("/api/plugins/oauth/refresh/discord", Json("""{"refreshToken":" "}"""));

        // Assert
        response.StatusCode.ShouldBe(HttpStatusCode.BadRequest);
    }

    [Fact(DisplayName = "When the provider is not registered, RefreshOAuthToken returns NotFound.")]
    public async Task RefreshOAuthToken_UnknownProvider_ReturnsNotFound()
    {
        // Arrange
        await ResetStateAsync();
        using var client = await UserClient("oauth-refresh-missing@test.com");

        // Act
        var response = await client.PostAsync("/api/plugins/oauth/refresh/missing", Json("""{"refreshToken":"refresh"}"""));

        // Assert
        response.StatusCode.ShouldBe(HttpStatusCode.NotFound);
    }
}
