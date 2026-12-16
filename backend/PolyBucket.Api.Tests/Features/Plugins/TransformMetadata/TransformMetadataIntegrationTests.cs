using System.Collections.Generic;
using System.Collections.Generic;
using System.Net;
using System.Net.Http.Json;
using Shouldly;
using Xunit;

namespace PolyBucket.Api.Tests.Features.Plugins.TransformMetadata;

[Collection("TestCollection")]
public class TransformMetadataIntegrationTests : PluginsIntegrationTest
{
    public TransformMetadataIntegrationTests(TestCollectionFixture testFixture) : base(testFixture)
    {
    }

    [Fact(DisplayName = "When the request is unauthenticated, TransformMetadata returns Unauthorized.")]
    public async Task TransformMetadata_WithoutAuthentication_ReturnsUnauthorized()
    {
        // Arrange
        await ResetStateAsync();
        var client = Factory.CreateClient();

        // Act
        var response = await client.PostAsJsonAsync("/api/plugins/metadata/transform/model", new { fieldValues = new Dictionary<string, object>() });

        // Assert
        response.StatusCode.ShouldBe(HttpStatusCode.Unauthorized);
    }

    [Fact(DisplayName = "When field values are null, TransformMetadata returns BadRequest.")]
    public async Task TransformMetadata_NullValues_ReturnsBadRequest()
    {
        // Arrange
        await ResetStateAsync();
        using var client = await UserClient("transform-null@test.com");

        // Act
        var response = await client.PostAsync("/api/plugins/metadata/transform/model", Json("""{"fieldValues":null}"""));

        // Assert
        response.StatusCode.ShouldBe(HttpStatusCode.BadRequest);
    }

    [Fact(DisplayName = "When field values are empty, TransformMetadata returns Ok.")]
    public async Task TransformMetadata_Empty_ReturnsOk()
    {
        // Arrange
        await ResetStateAsync();
        using var client = await UserClient("transform-empty@test.com");

        // Act
        var response = await client.PostAsync("/api/plugins/metadata/transform/model", Json("""{"fieldValues":{}}"""));

        // Assert
        response.StatusCode.ShouldBe(HttpStatusCode.OK);
    }
}
