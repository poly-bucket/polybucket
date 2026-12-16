using System.Collections.Generic;
using System.Collections.Generic;
using System.Net;
using System.Net.Http.Json;
using Shouldly;
using Xunit;

namespace PolyBucket.Api.Tests.Features.Plugins.ValidateOAuthToken;

[Collection("TestCollection")]
public class ValidateOAuthTokenIntegrationTests : PluginsIntegrationTest
{
    public ValidateOAuthTokenIntegrationTests(TestCollectionFixture testFixture) : base(testFixture)
    {
    }

    [Fact(DisplayName = "When the request is unauthenticated, ValidateOAuthToken returns Unauthorized.")]
    public async Task ValidateOAuthToken_WithoutAuthentication_ReturnsUnauthorized()
    {
        // Arrange
        await ResetStateAsync();
        var client = Factory.CreateClient();

        // Act
        var response = await client.PostAsJsonAsync("/api/plugins/oauth/validate/test", new { accessToken = "t" });

        // Assert
        response.StatusCode.ShouldBe(HttpStatusCode.Unauthorized);
    }

    [Fact(DisplayName = "When the access token is blank, ValidateOAuthToken returns BadRequest.")]
    public async Task ValidateOAuthToken_BlankToken_ReturnsBadRequest()
    {
        // Arrange
        await ResetStateAsync();
        using var client = await UserClient("oauth-validate-blank@test.com");

        // Act
        var response = await client.PostAsync("/api/plugins/oauth/validate/discord", Json("""{"accessToken":" "}"""));

        // Assert
        response.StatusCode.ShouldBe(HttpStatusCode.BadRequest);
    }

    [Fact(DisplayName = "When the provider is not registered, ValidateOAuthToken returns NotFound.")]
    public async Task ValidateOAuthToken_UnknownProvider_ReturnsNotFound()
    {
        // Arrange
        await ResetStateAsync();
        using var client = await UserClient("oauth-validate-missing@test.com");

        // Act
        var response = await client.PostAsync("/api/plugins/oauth/validate/missing", Json("""{"accessToken":"token"}"""));

        // Assert
        response.StatusCode.ShouldBe(HttpStatusCode.NotFound);
    }
}
