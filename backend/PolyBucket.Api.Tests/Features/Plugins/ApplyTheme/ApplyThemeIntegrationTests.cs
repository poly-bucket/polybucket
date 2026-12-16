using System.Collections.Generic;
using System.Net;
using System.Net.Http.Json;
using Shouldly;
using Xunit;

namespace PolyBucket.Api.Tests.Features.Plugins.ApplyTheme;

[Collection("TestCollection")]
public class ApplyThemeIntegrationTests : PluginsIntegrationTest
{
    public ApplyThemeIntegrationTests(TestCollectionFixture testFixture) : base(testFixture)
    {
    }

    [Fact(DisplayName = "When the request is unauthenticated, ApplyTheme returns Unauthorized.")]
    public async Task ApplyTheme_WithoutAuthentication_ReturnsUnauthorized()
    {
        // Arrange
        await ResetStateAsync();
        var client = Factory.CreateClient();

        // Act
        var response = await client.PostAsync("/api/plugins/themes/test/apply", null);

        // Assert
        response.StatusCode.ShouldBe(HttpStatusCode.Unauthorized);
    }

    [Fact(DisplayName = "When the theme plugin is not installed, ApplyTheme still returns Ok.")]
    public async Task ApplyTheme_UnknownPlugin_ReturnsOk()
    {
        // Arrange
        await ResetStateAsync();
        using var client = await UserClient("apply-theme@test.com");

        // Act
        var response = await client.PostAsync("/api/plugins/themes/not-installed/apply", Json("{}"));

        // Assert
        response.StatusCode.ShouldBe(HttpStatusCode.OK);
    }
}
