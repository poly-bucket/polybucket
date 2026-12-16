using System.Collections.Generic;
using System.Net;
using System.Net.Http.Json;
using Shouldly;
using Xunit;

namespace PolyBucket.Api.Tests.Features.Plugins.GetMetadataSchema;

[Collection("TestCollection")]
public class GetMetadataSchemaIntegrationTests : PluginsIntegrationTest
{
    public GetMetadataSchemaIntegrationTests(TestCollectionFixture testFixture) : base(testFixture)
    {
    }

    [Fact(DisplayName = "When the request is unauthenticated, GetMetadataSchema returns Unauthorized.")]
    public async Task GetMetadataSchema_WithoutAuthentication_ReturnsUnauthorized()
    {
        // Arrange
        await ResetStateAsync();
        var client = Factory.CreateClient();

        // Act
        var response = await client.GetAsync("/api/plugins/metadata/schema/model");

        // Assert
        response.StatusCode.ShouldBe(HttpStatusCode.Unauthorized);
    }

    [Fact(DisplayName = "When no metadata plugins are registered, GetMetadataSchema returns Ok.")]
    public async Task GetMetadataSchema_User_ReturnsOk()
    {
        // Arrange
        await ResetStateAsync();
        using var client = await UserClient("schema@test.com");

        // Act
        var response = await client.GetAsync("/api/plugins/metadata/schema/model");

        // Assert
        response.StatusCode.ShouldBe(HttpStatusCode.OK);
    }
}
