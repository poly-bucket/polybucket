using System.Collections.Generic;
using System.Net;
using System.Net.Http.Json;
using Shouldly;
using Xunit;

namespace PolyBucket.Api.Tests.Features.Plugins.GetPlugins;

[Collection("TestCollection")]
public class GetPluginsIntegrationTests : PluginsIntegrationTest
{
    public GetPluginsIntegrationTests(TestCollectionFixture testFixture) : base(testFixture)
    {
    }

    [Fact(DisplayName = "When the request is unauthenticated, GetPlugins returns Unauthorized.")]
    public async Task GetPlugins_WithoutAuthentication_ReturnsUnauthorized()
    {
        // Arrange
        await ResetStateAsync();
        var client = Factory.CreateClient();

        // Act
        var response = await client.GetAsync("/api/plugins");

        // Assert
        response.StatusCode.ShouldBe(HttpStatusCode.Unauthorized);
    }

    [Fact(DisplayName = "When a user is authenticated, GetPlugins returns Ok with the loaded list.")]
    public async Task GetPlugins_User_ReturnsOk()
    {
        // Arrange
        await ResetStateAsync();
        using var client = await UserClient("plugins-user@test.com");

        // Act
        var response = await client.GetAsync("/api/plugins");

        // Assert
        response.StatusCode.ShouldBe(HttpStatusCode.OK);
        var body = await response.Content.ReadAsStringAsync();
        body.Trim().StartsWith("[").ShouldBeTrue();
    }

    [Fact(DisplayName = "When the site is private, anonymous GET plugins returns Unauthorized with the site access marker.")]
    public async Task GetPlugins_PrivateSiteAnonymous_ReturnsUnauthorized()
    {
        // Arrange
        await ResetStateAsync();
        await SetAllowPublicBrowsingAsync(false);

        // Act
        var response = await Factory.CreateClient().GetAsync("/api/plugins");

        // Assert
        AssertPrivateSiteDenied(response);
    }

    [Fact(DisplayName = "When the site is private, an authenticated GET plugins still returns Ok.")]
    public async Task GetPlugins_PrivateSiteUser_ReturnsOk()
    {
        // Arrange
        await ResetStateAsync();
        await SetAllowPublicBrowsingAsync(false);
        using var client = await UserClient("plugins-private@test.com");

        // Act
        var response = await client.GetAsync("/api/plugins");

        // Assert
        response.StatusCode.ShouldBe(HttpStatusCode.OK);
    }
}
