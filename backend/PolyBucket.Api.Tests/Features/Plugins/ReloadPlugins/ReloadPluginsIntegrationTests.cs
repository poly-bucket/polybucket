using System.Collections.Generic;
using System.Net;
using System.Net.Http.Json;
using Shouldly;
using Xunit;

namespace PolyBucket.Api.Tests.Features.Plugins.ReloadPlugins;

[Collection("TestCollection")]
public class ReloadPluginsIntegrationTests : PluginsIntegrationTest
{
    public ReloadPluginsIntegrationTests(TestCollectionFixture testFixture) : base(testFixture)
    {
    }

    [Fact(DisplayName = "When the request is unauthenticated, ReloadPlugins returns Unauthorized.")]
    public async Task ReloadPlugins_WithoutAuthentication_ReturnsUnauthorized()
    {
        // Arrange
        await ResetStateAsync();
        var client = Factory.CreateClient();

        // Act
        var response = await client.PostAsync("/api/plugins/reload", null);

        // Assert
        response.StatusCode.ShouldBe(HttpStatusCode.Unauthorized);
    }

    [Fact(DisplayName = "When the caller is not an admin, ReloadPlugins returns Forbidden.")]
    public async Task ReloadPlugins_User_ReturnsForbidden()
    {
        // Arrange
        await ResetStateAsync();
        using var client = await UserClient("reload-user@test.com");

        // Act
        var response = await client.PostAsync("/api/plugins/reload", Json("{}"));

        // Assert
        response.StatusCode.ShouldBe(HttpStatusCode.Forbidden);
    }

    [Fact(DisplayName = "When the caller has system settings but not the Admin role, ReloadPlugins returns Forbidden.")]
    public async Task ReloadPlugins_SystemSettingsWithoutAdmin_ReturnsForbidden()
    {
        // Arrange
        await ResetStateAsync();
        using var client = await ClientWithPermission("reload-settings@test.com", "admin.system.settings");

        // Act
        var response = await client.PostAsync("/api/plugins/reload", Json("{}"));

        // Assert
        response.StatusCode.ShouldBe(HttpStatusCode.Forbidden);
    }

    [Fact(DisplayName = "When the caller is an admin, ReloadPlugins returns Ok.")]
    public async Task ReloadPlugins_Admin_ReturnsOk()
    {
        // Arrange
        await ResetStateAsync();
        using var client = await AdminClient("reload-admin@test.com");

        // Act
        var response = await client.PostAsync("/api/plugins/reload", Json("{}"));

        // Assert
        response.StatusCode.ShouldBe(HttpStatusCode.OK);
    }
}
