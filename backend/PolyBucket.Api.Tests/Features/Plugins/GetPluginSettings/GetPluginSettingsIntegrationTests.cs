using System.Collections.Generic;
using System.Net;
using System.Net.Http.Json;
using Shouldly;
using Xunit;

namespace PolyBucket.Api.Tests.Features.Plugins.GetPluginSettings;

[Collection("TestCollection")]
public class GetPluginSettingsIntegrationTests : PluginsIntegrationTest
{
    public GetPluginSettingsIntegrationTests(TestCollectionFixture testFixture) : base(testFixture)
    {
    }

    [Fact(DisplayName = "When the request is unauthenticated, GetPluginSettings returns Unauthorized.")]
    public async Task GetPluginSettings_WithoutAuthentication_ReturnsUnauthorized()
    {
        // Arrange
        await ResetStateAsync();
        var client = Factory.CreateClient();

        // Act
        var response = await client.GetAsync("/api/plugins/test/settings");

        // Assert
        response.StatusCode.ShouldBe(HttpStatusCode.Unauthorized);
    }

    [Fact(DisplayName = "When the caller lacks plugin.configure, GetPluginSettings returns Forbidden.")]
    public async Task GetPluginSettings_User_ReturnsForbidden()
    {
        // Arrange
        await ResetStateAsync();
        using var client = await UserClient("settings-user@test.com");

        // Act
        var response = await client.GetAsync("/api/plugins/sample-plugin/settings");

        // Assert
        response.StatusCode.ShouldBe(HttpStatusCode.Forbidden);
    }

    [Fact(DisplayName = "When the plugin is unknown, an admin GetPluginSettings returns NotFound.")]
    public async Task GetPluginSettings_AdminUnknown_ReturnsNotFound()
    {
        // Arrange
        await ResetStateAsync();
        using var client = await AdminClient("settings-missing@test.com");

        // Act
        var response = await client.GetAsync("/api/plugins/missing-plugin/settings");

        // Assert
        response.StatusCode.ShouldBe(HttpStatusCode.NotFound);
    }

    [Fact(DisplayName = "When the plugin is loaded, an admin GetPluginSettings returns Ok.")]
    public async Task GetPluginSettings_AdminKnown_ReturnsOk()
    {
        // Arrange
        await ResetStateAsync();
        AddLoadedPlugin(SamplePlugin());
        using var client = await AdminClient("settings-known@test.com");

        try
        {
            // Act
            var response = await client.GetAsync("/api/plugins/sample-plugin/settings");

            // Assert
            response.StatusCode.ShouldBe(HttpStatusCode.OK);
        }
        finally
        {
            RemoveLoadedPlugin("sample-plugin");
        }
    }

    [Fact(DisplayName = "When a non-admin has only plugin.configure, settings succeed and overview stays forbidden.")]
    public async Task GetPluginSettings_ExtraConfigurePermission_ReturnsOk()
    {
        // Arrange
        await ResetStateAsync();
        AddLoadedPlugin(SamplePlugin());
        using var client = await ClientWithPermission("settings-grant@test.com", "plugin.configure");

        try
        {
            // Act
            var settings = await client.GetAsync("/api/plugins/sample-plugin/settings");
            var overview = await client.GetAsync("/api/plugins/overview");

            // Assert
            settings.StatusCode.ShouldBe(HttpStatusCode.OK);
            overview.StatusCode.ShouldBe(HttpStatusCode.Forbidden);
        }
        finally
        {
            RemoveLoadedPlugin("sample-plugin");
        }
    }
}
