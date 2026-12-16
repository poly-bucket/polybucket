using System.Collections.Generic;
using System.Net;
using System.Net.Http.Json;
using Shouldly;
using Xunit;

namespace PolyBucket.Api.Tests.Features.Plugins.GetOAuthUserInfo;

[Collection("TestCollection")]
public class GetOAuthUserInfoIntegrationTests : PluginsIntegrationTest
{
    public GetOAuthUserInfoIntegrationTests(TestCollectionFixture testFixture) : base(testFixture)
    {
    }

    [Fact(DisplayName = "When the request is unauthenticated, GetOAuthUserInfo returns Unauthorized.")]
    public async Task GetOAuthUserInfo_WithoutAuthentication_ReturnsUnauthorized()
    {
        // Arrange
        await ResetStateAsync();
        var client = Factory.CreateClient();

        // Act
        var response = await client.GetAsync("/api/plugins/oauth/userinfo/test?accessToken=t");

        // Assert
        response.StatusCode.ShouldBe(HttpStatusCode.Unauthorized);
    }

    [Fact(DisplayName = "When the access token is missing, GetOAuthUserInfo returns BadRequest.")]
    public async Task GetOAuthUserInfo_BlankToken_ReturnsBadRequest()
    {
        // Arrange
        await ResetStateAsync();
        using var client = await UserClient("oauth-user-blank@test.com");

        // Act
        var response = await client.GetAsync("/api/plugins/oauth/userinfo/discord");

        // Assert
        response.StatusCode.ShouldBe(HttpStatusCode.BadRequest);
    }

    [Fact(DisplayName = "When the provider is not registered, GetOAuthUserInfo returns NotFound.")]
    public async Task GetOAuthUserInfo_UnknownProvider_ReturnsNotFound()
    {
        // Arrange
        await ResetStateAsync();
        using var client = await UserClient("oauth-user-missing@test.com");

        // Act
        var response = await client.GetAsync("/api/plugins/oauth/userinfo/missing?accessToken=token");

        // Assert
        response.StatusCode.ShouldBe(HttpStatusCode.NotFound);
    }
}
