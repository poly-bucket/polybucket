using System.Collections.Generic;
using System.Net;
using System.Net.Http.Json;
using Shouldly;
using Xunit;

namespace PolyBucket.Api.Tests.Features.Plugins.GetPluginDetails;

[Collection("TestCollection")]
public class GetPluginDetailsIntegrationTests : PluginsIntegrationTest
{
    public GetPluginDetailsIntegrationTests(TestCollectionFixture testFixture) : base(testFixture)
    {
    }

    [Fact(DisplayName = "When the request is unauthenticated, GetPluginDetails returns Unauthorized.")]
    public async Task GetPluginDetails_WithoutAuthentication_ReturnsUnauthorized()
    {
        // Arrange
        await ResetStateAsync();
        var client = Factory.CreateClient();

        // Act
        var response = await client.GetAsync("/api/plugins/test/details");

        // Assert
        response.StatusCode.ShouldBe(HttpStatusCode.Unauthorized);
    }

    [Fact(DisplayName = "When the caller lacks plugin.manage, GetPluginDetails returns Forbidden.")]
    public async Task GetPluginDetails_User_ReturnsForbidden()
    {
        // Arrange
        await ResetStateAsync();
        using var client = await UserClient("details-user@test.com");

        // Act
        var response = await client.GetAsync("/api/plugins/sample-plugin/details");

        // Assert
        response.StatusCode.ShouldBe(HttpStatusCode.Forbidden);
    }

    [Fact(DisplayName = "When the plugin is unknown, an admin GetPluginDetails returns NotFound.")]
    public async Task GetPluginDetails_AdminUnknown_ReturnsNotFound()
    {
        // Arrange
        await ResetStateAsync();
        using var client = await AdminClient("details-missing@test.com");

        // Act
        var response = await client.GetAsync("/api/plugins/missing-plugin/details");

        // Assert
        response.StatusCode.ShouldBe(HttpStatusCode.NotFound);
    }

    [Fact(DisplayName = "When the plugin is loaded, an admin GetPluginDetails returns Ok.")]
    public async Task GetPluginDetails_AdminKnown_ReturnsOk()
    {
        // Arrange
        await ResetStateAsync();
        AddLoadedPlugin(SamplePlugin());
        using var client = await AdminClient("details-known@test.com");

        try
        {
            // Act
            var response = await client.GetAsync("/api/plugins/sample-plugin/details");

            // Assert
            response.StatusCode.ShouldBe(HttpStatusCode.OK);
        }
        finally
        {
            RemoveLoadedPlugin("sample-plugin");
        }
    }
}
