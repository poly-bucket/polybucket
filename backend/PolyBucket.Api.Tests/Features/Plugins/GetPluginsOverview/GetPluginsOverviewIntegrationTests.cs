using System.Collections.Generic;
using System.Net;
using System.Net.Http.Json;
using Shouldly;
using Xunit;

namespace PolyBucket.Api.Tests.Features.Plugins.GetPluginsOverview;

[Collection("TestCollection")]
public class GetPluginsOverviewIntegrationTests : PluginsIntegrationTest
{
    public GetPluginsOverviewIntegrationTests(TestCollectionFixture testFixture) : base(testFixture)
    {
    }

    [Fact(DisplayName = "When the request is unauthenticated, GetPluginsOverview returns Unauthorized.")]
    public async Task GetPluginsOverview_WithoutAuthentication_ReturnsUnauthorized()
    {
        // Arrange
        await ResetStateAsync();
        var client = Factory.CreateClient();

        // Act
        var response = await client.GetAsync("/api/plugins/overview");

        // Assert
        response.StatusCode.ShouldBe(HttpStatusCode.Unauthorized);
    }

    [Fact(DisplayName = "When the caller lacks plugin.manage, GetPluginsOverview returns Forbidden.")]
    public async Task GetPluginsOverview_User_ReturnsForbidden()
    {
        // Arrange
        await ResetStateAsync();
        using var client = await UserClient("overview-user@test.com");

        // Act
        var response = await client.GetAsync("/api/plugins/overview");

        // Assert
        response.StatusCode.ShouldBe(HttpStatusCode.Forbidden);
    }

    [Fact(DisplayName = "When the caller is an admin, GetPluginsOverview returns Ok.")]
    public async Task GetPluginsOverview_Admin_ReturnsOk()
    {
        // Arrange
        await ResetStateAsync();
        using var client = await AdminClient("overview-admin@test.com");

        // Act
        var response = await client.GetAsync("/api/plugins/overview");

        // Assert
        response.StatusCode.ShouldBe(HttpStatusCode.OK);
    }
}
