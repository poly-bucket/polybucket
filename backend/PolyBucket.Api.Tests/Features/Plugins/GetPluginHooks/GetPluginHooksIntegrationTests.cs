using System.Collections.Generic;
using System.Net;
using System.Net.Http.Json;
using Shouldly;
using Xunit;

namespace PolyBucket.Api.Tests.Features.Plugins.GetPluginHooks;

[Collection("TestCollection")]
public class GetPluginHooksIntegrationTests : PluginsIntegrationTest
{
    public GetPluginHooksIntegrationTests(TestCollectionFixture testFixture) : base(testFixture)
    {
    }

    [Fact(DisplayName = "When the request is unauthenticated, GetPluginHooks returns Unauthorized.")]
    public async Task GetPluginHooks_WithoutAuthentication_ReturnsUnauthorized()
    {
        // Arrange
        await ResetStateAsync();
        var client = Factory.CreateClient();

        // Act
        var response = await client.GetAsync("/api/plugins/hooks");

        // Assert
        response.StatusCode.ShouldBe(HttpStatusCode.Unauthorized);
    }

    [Fact(DisplayName = "When the caller lacks plugin.manage, GetPluginHooks returns Forbidden.")]
    public async Task GetPluginHooks_User_ReturnsForbidden()
    {
        // Arrange
        await ResetStateAsync();
        using var client = await UserClient("hooks-user@test.com");

        // Act
        var response = await client.GetAsync("/api/plugins/hooks");

        // Assert
        response.StatusCode.ShouldBe(HttpStatusCode.Forbidden);
    }

    [Fact(DisplayName = "When the caller is an admin, GetPluginHooks returns Ok.")]
    public async Task GetPluginHooks_Admin_ReturnsOk()
    {
        // Arrange
        await ResetStateAsync();
        using var client = await AdminClient("hooks-admin@test.com");

        // Act
        var response = await client.GetAsync("/api/plugins/hooks");

        // Assert
        response.StatusCode.ShouldBe(HttpStatusCode.OK);
    }

    [Fact(DisplayName = "When a non-admin has only plugin.manage, hooks succeed and settings stay forbidden.")]
    public async Task GetPluginHooks_ExtraManagePermission_ReturnsOk()
    {
        // Arrange
        await ResetStateAsync();
        using var client = await ClientWithPermission("hooks-grant@test.com", "plugin.manage");

        // Act
        var hooks = await client.GetAsync("/api/plugins/hooks");
        var settings = await client.GetAsync("/api/plugins/sample-plugin/settings");

        // Assert
        hooks.StatusCode.ShouldBe(HttpStatusCode.OK);
        settings.StatusCode.ShouldBe(HttpStatusCode.Forbidden);
    }
}
