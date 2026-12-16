using System.Collections.Generic;
using System.Net;
using System.Text.Json;
using System.Net.Http.Json;
using Shouldly;
using Xunit;

namespace PolyBucket.Api.Tests.Features.Plugins.GetMarketplacePluginInstallationStatus;

[Collection("TestCollection")]
public class GetMarketplacePluginInstallationStatusIntegrationTests : PluginsIntegrationTest
{
    public GetMarketplacePluginInstallationStatusIntegrationTests(TestCollectionFixture testFixture) : base(testFixture)
    {
    }

    [Fact(DisplayName = "When the request is unauthenticated, GetMarketplacePluginInstallationStatus returns Unauthorized.")]
    public async Task GetMarketplacePluginInstallationStatus_WithoutAuthentication_ReturnsUnauthorized()
    {
        // Arrange
        await ResetStateAsync();
        var client = Factory.CreateClient();

        // Act
        var response = await client.GetAsync("/api/plugins/marketplace/test/status");

        // Assert
        response.StatusCode.ShouldBe(HttpStatusCode.Unauthorized);
    }

    [Fact(DisplayName = "When the plugin is not installed, GetMarketplacePluginInstallationStatus returns Ok.")]
    public async Task GetMarketplacePluginInstallationStatus_Unknown_ReturnsOk()
    {
        // Arrange
        await ResetStateAsync();
        using var client = await UserClient("market-status@test.com");

        // Act
        var response = await client.GetAsync("/api/plugins/marketplace/missing-plugin/status");

        // Assert
        response.StatusCode.ShouldBe(HttpStatusCode.OK);
        using var document = JsonDocument.Parse(await response.Content.ReadAsStringAsync());
        document.RootElement.GetProperty("isInstalled").GetBoolean().ShouldBeFalse();
    }

    [Fact(DisplayName = "When the site is private, anonymous GET marketplace status returns Unauthorized with the site access marker.")]
    public async Task GetMarketplacePluginInstallationStatus_PrivateSiteAnonymous_ReturnsUnauthorized()
    {
        // Arrange
        await ResetStateAsync();
        await SetAllowPublicBrowsingAsync(false);

        // Act
        var response = await Factory.CreateClient().GetAsync("/api/plugins/marketplace/missing-plugin/status");

        // Assert
        AssertPrivateSiteDenied(response);
    }

    [Fact(DisplayName = "When the site is private, an authenticated GET marketplace status still returns Ok.")]
    public async Task GetMarketplacePluginInstallationStatus_PrivateSiteUser_ReturnsOk()
    {
        // Arrange
        await ResetStateAsync();
        await SetAllowPublicBrowsingAsync(false);
        using var client = await UserClient("market-status-private@test.com");

        // Act
        var response = await client.GetAsync("/api/plugins/marketplace/missing-plugin/status");

        // Assert
        response.StatusCode.ShouldBe(HttpStatusCode.OK);
    }
}
