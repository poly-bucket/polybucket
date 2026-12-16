using System.Collections.Generic;
using System.Collections.Generic;
using System.Net;
using System.Net.Http.Json;
using Shouldly;
using Xunit;

namespace PolyBucket.Api.Tests.Features.Plugins.UpdatePluginSettings;

[Collection("TestCollection")]
public class UpdatePluginSettingsIntegrationTests : PluginsIntegrationTest
{
    public UpdatePluginSettingsIntegrationTests(TestCollectionFixture testFixture) : base(testFixture)
    {
    }

    [Fact(DisplayName = "When the request is unauthenticated, UpdatePluginSettings returns Unauthorized.")]
    public async Task UpdatePluginSettings_WithoutAuthentication_ReturnsUnauthorized()
    {
        // Arrange
        await ResetStateAsync();
        var client = Factory.CreateClient();

        // Act
        var response = await client.PutAsJsonAsync("/api/plugins/test/settings", new { settings = new Dictionary<string, object>() });

        // Assert
        response.StatusCode.ShouldBe(HttpStatusCode.Unauthorized);
    }

    [Fact(DisplayName = "When the caller lacks plugin.configure, UpdatePluginSettings returns Forbidden.")]
    public async Task UpdatePluginSettings_User_ReturnsForbidden()
    {
        // Arrange
        await ResetStateAsync();
        using var client = await UserClient("update-settings-user@test.com");

        // Act
        var response = await client.PutAsync("/api/plugins/sample-plugin/settings", Json("""{"settings":{}}"""));

        // Assert
        response.StatusCode.ShouldBe(HttpStatusCode.Forbidden);
    }

    [Fact(DisplayName = "When the plugin is unknown, an admin UpdatePluginSettings returns NotFound.")]
    public async Task UpdatePluginSettings_AdminUnknown_ReturnsNotFound()
    {
        // Arrange
        await ResetStateAsync();
        using var client = await AdminClient("update-settings-missing@test.com");

        // Act
        var response = await client.PutAsync("/api/plugins/missing-plugin/settings", Json("""{"settings":{}}"""));

        // Assert
        response.StatusCode.ShouldBe(HttpStatusCode.NotFound);
    }

    [Fact(DisplayName = "When a required setting is missing, an admin UpdatePluginSettings returns BadRequest.")]
    public async Task UpdatePluginSettings_AdminInvalid_ReturnsBadRequest()
    {
        // Arrange
        await ResetStateAsync();
        AddLoadedPlugin(SamplePlugin());
        using var client = await AdminClient("update-settings-invalid@test.com");

        try
        {
            // Act
            var response = await client.PutAsync("/api/plugins/sample-plugin/settings", Json("""{"settings":{"nope":"x"}}"""));

            // Assert
            response.StatusCode.ShouldBe(HttpStatusCode.BadRequest);
        }
        finally
        {
            RemoveLoadedPlugin("sample-plugin");
        }
    }
}
