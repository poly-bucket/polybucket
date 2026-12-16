using System.Collections.Generic;
using System.Net;
using System.Net.Http.Json;
using Shouldly;
using Xunit;

namespace PolyBucket.Api.Tests.Features.Plugins.GetMetadataPlugins;

[Collection("TestCollection")]
public class GetMetadataPluginsIntegrationTests : PluginsIntegrationTest
{
    public GetMetadataPluginsIntegrationTests(TestCollectionFixture testFixture) : base(testFixture)
    {
    }

    [Fact(DisplayName = "When the request is unauthenticated, GetMetadataPlugins returns Unauthorized.")]
    public async Task GetMetadataPlugins_WithoutAuthentication_ReturnsUnauthorized()
    {
        // Arrange
        await ResetStateAsync();
        var client = Factory.CreateClient();

        // Act
        var response = await client.GetAsync("/api/plugins/metadata/plugins");

        // Assert
        response.StatusCode.ShouldBe(HttpStatusCode.Unauthorized);
    }

    [Fact(DisplayName = "When a user is authenticated, GetMetadataPlugins returns Ok.")]
    public async Task GetMetadataPlugins_User_ReturnsOk()
    {
        // Arrange
        await ResetStateAsync();
        using var client = await UserClient("metadata-plugins@test.com");

        // Act
        var response = await client.GetAsync("/api/plugins/metadata/plugins");

        // Assert
        response.StatusCode.ShouldBe(HttpStatusCode.OK);
    }

    [Fact(DisplayName = "When the site is private, anonymous GET metadata plugins returns Unauthorized with the site access marker.")]
    public async Task GetMetadataPlugins_PrivateSiteAnonymous_ReturnsUnauthorized()
    {
        // Arrange
        await ResetStateAsync();
        await SetAllowPublicBrowsingAsync(false);

        // Act
        var response = await Factory.CreateClient().GetAsync("/api/plugins/metadata/plugins");

        // Assert
        AssertPrivateSiteDenied(response);
    }

    [Fact(DisplayName = "When the site is private, an authenticated GET metadata plugins still returns Ok.")]
    public async Task GetMetadataPlugins_PrivateSiteUser_ReturnsOk()
    {
        // Arrange
        await ResetStateAsync();
        await SetAllowPublicBrowsingAsync(false);
        using var client = await UserClient("metadata-plugins-private@test.com");

        // Act
        var response = await client.GetAsync("/api/plugins/metadata/plugins");

        // Assert
        response.StatusCode.ShouldBe(HttpStatusCode.OK);
    }
}
