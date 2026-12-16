using System.Collections.Generic;
using System.Collections.Generic;
using System.Net;
using System.Text.Json;
using System.Net.Http.Json;
using Shouldly;
using Xunit;

namespace PolyBucket.Api.Tests.Features.Plugins.ValidateMetadata;

[Collection("TestCollection")]
public class ValidateMetadataIntegrationTests : PluginsIntegrationTest
{
    public ValidateMetadataIntegrationTests(TestCollectionFixture testFixture) : base(testFixture)
    {
    }

    [Fact(DisplayName = "When the request is unauthenticated, ValidateMetadata returns Unauthorized.")]
    public async Task ValidateMetadata_WithoutAuthentication_ReturnsUnauthorized()
    {
        // Arrange
        await ResetStateAsync();
        var client = Factory.CreateClient();

        // Act
        var response = await client.PostAsJsonAsync("/api/plugins/metadata/validate/model/id1", new { fieldValues = new Dictionary<string, object>() });

        // Assert
        response.StatusCode.ShouldBe(HttpStatusCode.Unauthorized);
    }

    [Fact(DisplayName = "When field values are null, ValidateMetadata returns BadRequest.")]
    public async Task ValidateMetadata_NullValues_ReturnsBadRequest()
    {
        // Arrange
        await ResetStateAsync();
        using var client = await UserClient("validate-null@test.com");

        // Act
        var response = await client.PostAsync("/api/plugins/metadata/validate/model/entity-1", Json("""{"fieldValues":null}"""));

        // Assert
        response.StatusCode.ShouldBe(HttpStatusCode.BadRequest);
    }

    [Fact(DisplayName = "When no metadata plugins are registered, an empty map is valid.")]
    public async Task ValidateMetadata_Empty_ReturnsOk()
    {
        // Arrange
        await ResetStateAsync();
        using var client = await UserClient("validate-empty@test.com");

        // Act
        var response = await client.PostAsync("/api/plugins/metadata/validate/model/entity-1", Json("""{"fieldValues":{}}"""));

        // Assert
        response.StatusCode.ShouldBe(HttpStatusCode.OK);
        using var document = JsonDocument.Parse(await response.Content.ReadAsStringAsync());
        document.RootElement.GetProperty("isValid").GetBoolean().ShouldBeTrue();
    }
}
