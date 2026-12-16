using System.Collections.Generic;
using System.Net;
using System.Net.Http.Json;
using Shouldly;
using Xunit;

namespace PolyBucket.Api.Tests.Features.Plugins.GetDefaultMetadata;

[Collection("TestCollection")]
public class GetDefaultMetadataIntegrationTests : PluginsIntegrationTest
{
    public GetDefaultMetadataIntegrationTests(TestCollectionFixture testFixture) : base(testFixture)
    {
    }

    [Fact(DisplayName = "When the request is unauthenticated, GetDefaultMetadata returns Unauthorized.")]
    public async Task GetDefaultMetadata_WithoutAuthentication_ReturnsUnauthorized()
    {
        // Arrange
        await ResetStateAsync();
        var client = Factory.CreateClient();

        // Act
        var response = await client.GetAsync("/api/plugins/metadata/defaults/model");

        // Assert
        response.StatusCode.ShouldBe(HttpStatusCode.Unauthorized);
    }

    [Fact(DisplayName = "When no metadata plugins are registered, GetDefaultMetadata returns Ok.")]
    public async Task GetDefaultMetadata_User_ReturnsOk()
    {
        // Arrange
        await ResetStateAsync();
        using var client = await UserClient("defaults@test.com");

        // Act
        var response = await client.GetAsync("/api/plugins/metadata/defaults/model");

        // Assert
        response.StatusCode.ShouldBe(HttpStatusCode.OK);
    }
}
