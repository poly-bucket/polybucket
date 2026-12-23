using System.Collections.Generic;
using System.Net;
using System.Net.Http.Json;
using Shouldly;
using Xunit;

namespace PolyBucket.Api.Tests.Features.Plugins.RemoveTheme;

[Collection("TestCollection")]
public class RemoveThemeIntegrationTests : PluginsIntegrationTest
{
    public RemoveThemeIntegrationTests(TestCollectionFixture testFixture) : base(testFixture)
    {
    }

    [Fact(DisplayName = "When the request is unauthenticated, RemoveTheme returns Unauthorized.")]
    public async Task RemoveTheme_WithoutAuthentication_ReturnsUnauthorized()
    {
        // Arrange
        await ResetStateAsync();
        var client = Factory.CreateClient();

        // Act
        var response = await client.DeleteAsync("/api/plugins/themes/test");

        // Assert
        response.StatusCode.ShouldBe(HttpStatusCode.Unauthorized);
    }

    [Fact(DisplayName = "When the caller lacks PLUGIN_CONFIGURE, RemoveTheme returns Forbidden.")]
    public async Task RemoveTheme_User_ReturnsForbidden()
    {
        // Arrange
        await ResetStateAsync();
        using var client = await UserClient("remove-theme@test.com");

        // Act
        var response = await client.DeleteAsync("/api/plugins/themes/not-active");

        // Assert
        response.StatusCode.ShouldBe(HttpStatusCode.Forbidden);
    }

    [Fact(DisplayName = "When PLUGIN_CONFIGURE is granted and the theme is not active, RemoveTheme returns BadRequest.")]
    public async Task RemoveTheme_Inactive_ReturnsBadRequest()
    {
        // Arrange
        await ResetStateAsync();
        using var client = await ClientWithPermission("remove-theme-config@test.com", "plugin.configure");

        // Act
        var response = await client.DeleteAsync("/api/plugins/themes/not-active");

        // Assert
        response.StatusCode.ShouldBe(HttpStatusCode.BadRequest);
        (await response.Content.ReadAsStringAsync()).ShouldContain("not currently active");
    }
}
