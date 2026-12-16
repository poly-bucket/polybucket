using System.Collections.Generic;
using System.Net;
using System.Net.Http.Json;
using Shouldly;
using Xunit;

namespace PolyBucket.Api.Tests.Features.Plugins.GetInstalledPluginAsset;

[Collection("TestCollection")]
public class GetInstalledPluginAssetIntegrationTests : PluginsIntegrationTest
{
    public GetInstalledPluginAssetIntegrationTests(TestCollectionFixture testFixture) : base(testFixture)
    {
    }

    [Fact(DisplayName = "When the request is unauthenticated, GetInstalledPluginAsset returns Unauthorized.")]
    public async Task GetInstalledPluginAsset_WithoutAuthentication_ReturnsUnauthorized()
    {
        // Arrange
        await ResetStateAsync();
        var client = Factory.CreateClient();

        // Act
        var response = await client.GetAsync("/api/plugins/installed/test/assets/main.css");

        // Assert
        response.StatusCode.ShouldBe(HttpStatusCode.Unauthorized);
    }

    [Fact(DisplayName = "When the asset is missing, an authenticated GetInstalledPluginAsset returns NotFound.")]
    public async Task GetInstalledPluginAsset_Missing_ReturnsNotFound()
    {
        // Arrange
        await ResetStateAsync();
        using var client = await UserClient("asset-user@test.com");

        // Act
        var response = await client.GetAsync("/api/plugins/installed/missing-plugin/assets/styles/theme.css");

        // Assert
        response.StatusCode.ShouldBe(HttpStatusCode.NotFound);
    }
}
