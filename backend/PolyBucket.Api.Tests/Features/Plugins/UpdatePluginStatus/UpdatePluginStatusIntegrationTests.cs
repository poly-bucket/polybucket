using System.Collections.Generic;
using System.Collections.Generic;
using System.Net;
using System.Net.Http.Json;
using Shouldly;
using Xunit;

namespace PolyBucket.Api.Tests.Features.Plugins.UpdatePluginStatus;

[Collection("TestCollection")]
public class UpdatePluginStatusIntegrationTests : PluginsIntegrationTest
{
    public UpdatePluginStatusIntegrationTests(TestCollectionFixture testFixture) : base(testFixture)
    {
    }

    [Fact(DisplayName = "When the request is unauthenticated, UpdatePluginStatus returns Unauthorized.")]
    public async Task UpdatePluginStatus_WithoutAuthentication_ReturnsUnauthorized()
    {
        // Arrange
        await ResetStateAsync();
        var client = Factory.CreateClient();

        // Act
        var response = await client.PutAsJsonAsync("/api/plugins/test/status", new { enabled = true });

        // Assert
        response.StatusCode.ShouldBe(HttpStatusCode.Unauthorized);
    }

    [Fact(DisplayName = "When the caller lacks plugin.configure, UpdatePluginStatus returns Forbidden.")]
    public async Task UpdatePluginStatus_User_ReturnsForbidden()
    {
        // Arrange
        await ResetStateAsync();
        using var client = await UserClient("status-user@test.com");

        // Act
        var response = await client.PutAsync("/api/plugins/missing-plugin/status", Json("""{"enabled":false}"""));

        // Assert
        response.StatusCode.ShouldBe(HttpStatusCode.Forbidden);
    }

    [Fact(DisplayName = "When the plugin is unknown, an admin UpdatePluginStatus returns NotFound.")]
    public async Task UpdatePluginStatus_AdminUnknown_ReturnsNotFound()
    {
        // Arrange
        await ResetStateAsync();
        using var client = await AdminClient("status-missing@test.com");

        // Act
        var response = await client.PutAsync("/api/plugins/missing-plugin/status", Json("""{"enabled":true}"""));

        // Assert
        response.StatusCode.ShouldBe(HttpStatusCode.NotFound);
    }

    [Fact(DisplayName = "When the plugin cannot be disabled, an admin UpdatePluginStatus returns BadRequest.")]
    public async Task UpdatePluginStatus_AdminLocked_ReturnsBadRequest()
    {
        // Arrange
        await ResetStateAsync();
        AddLoadedPlugin(LockedPlugin());
        using var client = await AdminClient("status-locked@test.com");

        try
        {
            // Act
            var response = await client.PutAsync("/api/plugins/locked-plugin/status", Json("""{"enabled":false}"""));

            // Assert
            response.StatusCode.ShouldBe(HttpStatusCode.BadRequest);
            (await response.Content.ReadAsStringAsync()).ShouldContain("cannot be disabled");
        }
        finally
        {
            RemoveLoadedPlugin("locked-plugin");
        }
    }
}
