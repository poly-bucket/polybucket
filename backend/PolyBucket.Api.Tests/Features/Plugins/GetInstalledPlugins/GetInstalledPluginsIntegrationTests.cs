using System.Collections.Generic;
using System.Net;
using System.Net.Http.Json;
using Shouldly;
using Xunit;

namespace PolyBucket.Api.Tests.Features.Plugins.GetInstalledPlugins;

[Collection("TestCollection")]
public class GetInstalledPluginsIntegrationTests : PluginsIntegrationTest
{
    public GetInstalledPluginsIntegrationTests(TestCollectionFixture testFixture) : base(testFixture)
    {
    }

    [Fact(DisplayName = "When the request is unauthenticated, GetInstalledPlugins returns Unauthorized.")]
    public async Task GetInstalledPlugins_WithoutAuthentication_ReturnsUnauthorized()
    {
        // Arrange
        await ResetStateAsync();
        var client = Factory.CreateClient();

        // Act
        var response = await client.GetAsync("/api/plugins/installed");

        // Assert
        response.StatusCode.ShouldBe(HttpStatusCode.Unauthorized);
    }

    [Fact(DisplayName = "When a user is authenticated, GetInstalledPlugins returns Ok.")]
    public async Task GetInstalledPlugins_User_ReturnsOk()
    {
        // Arrange
        await ResetStateAsync();
        using var client = await UserClient("installed-user@test.com");

        // Act
        var response = await client.GetAsync("/api/plugins/installed");

        // Assert
        response.StatusCode.ShouldBe(HttpStatusCode.OK);
    }
}
