using System.Collections.Generic;
using System.Net;
using System.Net.Http.Json;
using Shouldly;
using Xunit;

namespace PolyBucket.Api.Tests.Features.Plugins.GetOAuthProviders;

[Collection("TestCollection")]
public class GetOAuthProvidersIntegrationTests : PluginsIntegrationTest
{
    public GetOAuthProvidersIntegrationTests(TestCollectionFixture testFixture) : base(testFixture)
    {
    }

    [Fact(DisplayName = "When the request is unauthenticated, GetOAuthProviders returns Unauthorized.")]
    public async Task GetOAuthProviders_WithoutAuthentication_ReturnsUnauthorized()
    {
        // Arrange
        await ResetStateAsync();
        var client = Factory.CreateClient();

        // Act
        var response = await client.GetAsync("/api/plugins/oauth/providers");

        // Assert
        response.StatusCode.ShouldBe(HttpStatusCode.Unauthorized);
    }

    [Fact(DisplayName = "When no OAuth providers are registered, GetOAuthProviders returns Ok.")]
    public async Task GetOAuthProviders_User_ReturnsOk()
    {
        // Arrange
        await ResetStateAsync();
        using var client = await UserClient("oauth-providers@test.com");

        // Act
        var response = await client.GetAsync("/api/plugins/oauth/providers");

        // Assert
        response.StatusCode.ShouldBe(HttpStatusCode.OK);
        (await response.Content.ReadAsStringAsync()).Trim().ShouldBe("[]");
    }

    [Fact(DisplayName = "When the site is private, anonymous GET OAuth providers returns Unauthorized with the site access marker.")]
    public async Task GetOAuthProviders_PrivateSiteAnonymous_ReturnsUnauthorized()
    {
        // Arrange
        await ResetStateAsync();
        await SetAllowPublicBrowsingAsync(false);

        // Act
        var response = await Factory.CreateClient().GetAsync("/api/plugins/oauth/providers");

        // Assert
        AssertPrivateSiteDenied(response);
    }

    [Fact(DisplayName = "When the site is private, an authenticated GET OAuth providers still returns Ok.")]
    public async Task GetOAuthProviders_PrivateSiteUser_ReturnsOk()
    {
        // Arrange
        await ResetStateAsync();
        await SetAllowPublicBrowsingAsync(false);
        using var client = await UserClient("oauth-providers-private@test.com");

        // Act
        var response = await client.GetAsync("/api/plugins/oauth/providers");

        // Assert
        response.StatusCode.ShouldBe(HttpStatusCode.OK);
    }
}
