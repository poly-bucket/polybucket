using System.Collections.Generic;
using System.Collections.Generic;
using System.Net;
using System.Net.Http.Json;
using Shouldly;
using Xunit;

namespace PolyBucket.Api.Tests.Features.Plugins.UpdateThemeSettings;

[Collection("TestCollection")]
public class UpdateThemeSettingsIntegrationTests : PluginsIntegrationTest
{
    public UpdateThemeSettingsIntegrationTests(TestCollectionFixture testFixture) : base(testFixture)
    {
    }

    [Fact(DisplayName = "When the request is unauthenticated, UpdateThemeSettings returns Unauthorized.")]
    public async Task UpdateThemeSettings_WithoutAuthentication_ReturnsUnauthorized()
    {
        // Arrange
        await ResetStateAsync();
        var client = Factory.CreateClient();

        // Act
        var response = await client.PutAsJsonAsync("/api/plugins/themes/test/settings", new { primaryColor = "#000" });

        // Assert
        response.StatusCode.ShouldBe(HttpStatusCode.Unauthorized);
    }

    [Fact(DisplayName = "When the caller lacks PLUGIN_CONFIGURE, UpdateThemeSettings returns Forbidden.")]
    public async Task UpdateThemeSettings_User_ReturnsForbidden()
    {
        // Arrange
        await ResetStateAsync();
        using var client = await UserClient("update-theme@test.com");

        // Act
        var response = await client.PutAsync("/api/plugins/themes/not-active/settings", Json("""{"primaryColor":"#111111"}"""));

        // Assert
        response.StatusCode.ShouldBe(HttpStatusCode.Forbidden);
    }

    [Fact(DisplayName = "When PLUGIN_CONFIGURE is granted and the theme is not active, UpdateThemeSettings returns BadRequest.")]
    public async Task UpdateThemeSettings_Inactive_ReturnsBadRequest()
    {
        // Arrange
        await ResetStateAsync();
        using var client = await ClientWithPermission("update-theme-config@test.com", "plugin.configure");

        // Act
        var response = await client.PutAsync("/api/plugins/themes/not-active/settings", Json("""{"primaryColor":"#111111"}"""));

        // Assert
        response.StatusCode.ShouldBe(HttpStatusCode.BadRequest);
        (await response.Content.ReadAsStringAsync()).ShouldContain("not currently active");
    }
}
