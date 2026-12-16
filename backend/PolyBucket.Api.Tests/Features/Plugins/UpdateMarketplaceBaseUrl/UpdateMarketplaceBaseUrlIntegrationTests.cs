using System.Collections.Generic;
using System.Collections.Generic;
using System.Net;
using System.Net.Http.Json;
using Shouldly;
using Xunit;

namespace PolyBucket.Api.Tests.Features.Plugins.UpdateMarketplaceBaseUrl;

[Collection("TestCollection")]
public class UpdateMarketplaceBaseUrlIntegrationTests : PluginsIntegrationTest
{
    public UpdateMarketplaceBaseUrlIntegrationTests(TestCollectionFixture testFixture) : base(testFixture)
    {
    }

    [Fact(DisplayName = "When the request is unauthenticated, UpdateMarketplaceBaseUrl returns Unauthorized.")]
    public async Task UpdateMarketplaceBaseUrl_WithoutAuthentication_ReturnsUnauthorized()
    {
        // Arrange
        await ResetStateAsync();
        var client = Factory.CreateClient();

        // Act
        var response = await client.PutAsJsonAsync("/api/admin/marketplace/base-url", new { baseUrl = "https://example.com" });

        // Assert
        response.StatusCode.ShouldBe(HttpStatusCode.Unauthorized);
    }

    [Fact(DisplayName = "When the caller lacks system settings, UpdateMarketplaceBaseUrl returns Forbidden.")]
    public async Task UpdateMarketplaceBaseUrl_User_ReturnsForbidden()
    {
        // Arrange
        await ResetStateAsync();
        using var client = await UserClient("market-save-user@test.com");

        // Act
        var response = await client.PutAsync("/api/admin/marketplace/base-url", Json("""{"baseUrl":"https://market.example.com"}"""));

        // Assert
        response.StatusCode.ShouldBe(HttpStatusCode.Forbidden);
    }

    [Fact(DisplayName = "When the base URL is relative, an admin UpdateMarketplaceBaseUrl returns BadRequest.")]
    public async Task UpdateMarketplaceBaseUrl_Relative_ReturnsBadRequest()
    {
        // Arrange
        await ResetStateAsync();
        using var client = await AdminClient("market-save-bad@test.com");

        // Act
        var response = await client.PutAsync("/api/admin/marketplace/base-url", Json("""{"baseUrl":"/marketplace"}"""));

        // Assert
        response.StatusCode.ShouldBe(HttpStatusCode.BadRequest);
    }

    [Fact(DisplayName = "When the base URL is https, an admin save strips the path and the following GET returns the origin.")]
    public async Task UpdateMarketplaceBaseUrl_Https_ReturnsOrigin()
    {
        // Arrange
        await ResetStateAsync();
        using var client = await AdminClient("market-save-ok@test.com");

        // Act
        var saved = await client.PutAsync("/api/admin/marketplace/base-url", Json("""{"baseUrl":"https://market.example.com/catalog"}"""));
        var read = await client.GetAsync("/api/admin/marketplace/base-url");

        // Assert
        saved.StatusCode.ShouldBe(HttpStatusCode.OK);
        (await saved.Content.ReadAsStringAsync()).ShouldContain("https://market.example.com");
        (await saved.Content.ReadAsStringAsync()).ShouldNotContain("/catalog");
        read.StatusCode.ShouldBe(HttpStatusCode.OK);
        (await read.Content.ReadAsStringAsync()).ShouldContain("https://market.example.com");
    }
}
