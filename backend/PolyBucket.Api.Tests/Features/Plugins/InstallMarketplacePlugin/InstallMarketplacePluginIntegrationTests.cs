using System.Collections.Generic;
using System.Net;
using System.Net.Http.Json;
using Shouldly;
using Xunit;

namespace PolyBucket.Api.Tests.Features.Plugins.InstallMarketplacePlugin;

[Collection("TestCollection")]
public class InstallMarketplacePluginIntegrationTests : PluginsIntegrationTest
{
    public InstallMarketplacePluginIntegrationTests(TestCollectionFixture testFixture) : base(testFixture)
    {
    }

    [Fact(DisplayName = "When the request is unauthenticated, InstallMarketplacePlugin returns Unauthorized.")]
    public async Task InstallMarketplacePlugin_WithoutAuthentication_ReturnsUnauthorized()
    {
        // Arrange
        await ResetStateAsync();
        var client = Factory.CreateClient();

        // Act
        var response = await client.PostAsync("/api/plugins/marketplace/test/install", null);

        // Assert
        response.StatusCode.ShouldBe(HttpStatusCode.Unauthorized);
    }

    [Fact(DisplayName = "When the caller lacks system settings, InstallMarketplacePlugin returns Forbidden.")]
    public async Task InstallMarketplacePlugin_User_ReturnsForbidden()
    {
        // Arrange
        await ResetStateAsync();
        using var client = await UserClient("market-install-user@test.com");

        // Act
        var response = await client.PostAsync("/api/plugins/marketplace/sample/install", Json("{}"));

        // Assert
        response.StatusCode.ShouldBe(HttpStatusCode.Forbidden);
    }
}
