using System.Collections.Generic;
using System.Net;
using System.Net.Http.Json;
using PolyBucket.Api.Features.Plugins.GetPluginsOverview.Domain;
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

    [Fact(DisplayName = "When the caller is an admin, GetPluginsOverview does not list a federation plugin.")]
    public async Task GetPluginsOverview_Admin_DoesNotListFederationPlugin()
    {
        // Arrange
        await ResetStateAsync();
        using var client = await AdminClient("overview-fed-plugin@test.com");

        // Act
        var response = await client.GetAsync("/api/plugins/overview");
        var body = await response.Content.ReadFromJsonAsync<GetPluginsOverviewResponse>();

        // Assert
        response.StatusCode.ShouldBe(HttpStatusCode.OK);
        body.ShouldNotBeNull();
        body.PluginSummaries.Select(summary => summary.Id).ShouldNotContain("default-federation-plugin");
        body.PluginSummaries.Any(summary =>
                summary.Id.Contains("federation", StringComparison.OrdinalIgnoreCase)
                && summary.Name.Contains("Federation Plugin", StringComparison.OrdinalIgnoreCase))
            .ShouldBeFalse();
    }
}
