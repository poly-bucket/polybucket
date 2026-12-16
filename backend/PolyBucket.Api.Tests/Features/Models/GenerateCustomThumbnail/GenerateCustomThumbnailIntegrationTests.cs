using System.Net;
using System.Net.Http.Headers;
using System.Net.Http.Json;
using System.Text.Json;
using Shouldly;
using Xunit;

namespace PolyBucket.Api.Tests.Features.Models.GenerateCustomThumbnail;

[Collection("TestCollection")]
public class GenerateCustomThumbnailIntegrationTests : BaseIntegrationTest
{
    public GenerateCustomThumbnailIntegrationTests(TestCollectionFixture testFixture) : base(testFixture)
    {
    }

    [Fact(DisplayName = "When generating a custom thumbnail without authentication, the endpoint returns Unauthorized.")]
    public async Task GenerateCustomThumbnail_Anonymous_ReturnsUnauthorized()
    {
        // Arrange
        await ResetStateAsync();
        var client = Factory.CreateClient();

        // Act
        var response = await client.PostAsJsonAsync($"/api/models/{Guid.NewGuid()}/custom-thumbnail", new { settings = new { } });

        // Assert
        response.StatusCode.ShouldBe(HttpStatusCode.Unauthorized);
    }

    [Fact(DisplayName = "When settings are present, the custom thumbnail endpoint returns queued for that model.")]
    public async Task GenerateCustomThumbnail_WithSettings_ReturnsQueued()
    {
        // Arrange
        await ResetStateAsync();
        var user = await UserFactory.CreateTestUser();
        var client = await ClientFor(user.Email);
        var modelId = Guid.NewGuid();

        // Act
        var response = await client.PostAsJsonAsync(
            $"/api/models/{modelId}/custom-thumbnail",
            new { modelFileUrl = "models/a.stl", fileType = "stl", settings = new { } });

        // Assert
        response.StatusCode.ShouldBe(HttpStatusCode.OK);
        using var doc = JsonDocument.Parse(await response.Content.ReadAsStringAsync());
        doc.RootElement.GetProperty("status").GetString().ShouldBe("queued");
        doc.RootElement.GetProperty("modelId").GetGuid().ShouldBe(modelId);
    }

    [Fact(DisplayName = "When settings are null, the custom thumbnail endpoint returns BadRequest.")]
    public async Task GenerateCustomThumbnail_NullSettings_ReturnsBadRequest()
    {
        // Arrange
        await ResetStateAsync();
        var user = await UserFactory.CreateTestUser();
        var client = await ClientFor(user.Email);

        // Act
        var response = await client.PostAsJsonAsync(
            $"/api/models/{Guid.NewGuid()}/custom-thumbnail",
            new { modelFileUrl = "models/a.stl", fileType = "stl", settings = (object?)null });

        // Assert
        response.StatusCode.ShouldBe(HttpStatusCode.BadRequest);
    }

    private async Task<HttpClient> ClientFor(string email)
    {
        var client = Factory.CreateClient();
        var token = await GetAuthTokenWithClient(client, email, "TestPassword123!");
        client.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue("Bearer", token);
        return client;
    }
}
