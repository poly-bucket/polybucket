using System.Collections.Generic;
using System.Net;
using System.Net.Http.Json;
using Shouldly;
using Xunit;

namespace PolyBucket.Api.Tests.Features.Plugins.GetActiveThemes;

[Collection("TestCollection")]
public class GetActiveThemesIntegrationTests : PluginsIntegrationTest
{
    public GetActiveThemesIntegrationTests(TestCollectionFixture testFixture) : base(testFixture)
    {
    }

    [Fact(DisplayName = "When the request is unauthenticated, GetActiveThemes returns Unauthorized.")]
    public async Task GetActiveThemes_WithoutAuthentication_ReturnsUnauthorized()
    {
        // Arrange
        await ResetStateAsync();
        var client = Factory.CreateClient();

        // Act
        var response = await client.GetAsync("/api/plugins/themes/active");

        // Assert
        response.StatusCode.ShouldBe(HttpStatusCode.Unauthorized);
    }

    [Fact(DisplayName = "When a user is authenticated, GetActiveThemes returns Ok.")]
    public async Task GetActiveThemes_User_ReturnsOk()
    {
        // Arrange
        await ResetStateAsync();
        using var client = await UserClient("active-themes@test.com");

        // Act
        var response = await client.GetAsync("/api/plugins/themes/active");

        // Assert
        response.StatusCode.ShouldBe(HttpStatusCode.OK);
    }

    [Fact(DisplayName = "When the site is private, anonymous GET active themes returns Unauthorized with the site access marker.")]
    public async Task GetActiveThemes_PrivateSiteAnonymous_ReturnsUnauthorized()
    {
        // Arrange
        await ResetStateAsync();
        await SetAllowPublicBrowsingAsync(false);

        // Act
        var response = await Factory.CreateClient().GetAsync("/api/plugins/themes/active");

        // Assert
        AssertPrivateSiteDenied(response);
    }

    [Fact(DisplayName = "When the site is private, an authenticated GET active themes still returns Ok.")]
    public async Task GetActiveThemes_PrivateSiteUser_ReturnsOk()
    {
        // Arrange
        await ResetStateAsync();
        await SetAllowPublicBrowsingAsync(false);
        using var client = await UserClient("active-themes-private@test.com");

        // Act
        var response = await client.GetAsync("/api/plugins/themes/active");

        // Assert
        response.StatusCode.ShouldBe(HttpStatusCode.OK);
    }
}
