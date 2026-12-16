using System.Collections.Generic;
using System.Net;
using System.Net.Http.Json;
using Shouldly;
using Xunit;

namespace PolyBucket.Api.Tests.Features.Plugins.GetMarketplaceBaseUrl;

[Collection("TestCollection")]
public class GetMarketplaceBaseUrlIntegrationTests : PluginsIntegrationTest
{
    public GetMarketplaceBaseUrlIntegrationTests(TestCollectionFixture testFixture) : base(testFixture)
    {
    }

    [Fact(DisplayName = "When the request is unauthenticated, GetMarketplaceBaseUrl returns Unauthorized.")]
    public async Task GetMarketplaceBaseUrl_WithoutAuthentication_ReturnsUnauthorized()
    {
        // Arrange
        await ResetStateAsync();
        var client = Factory.CreateClient();

        // Act
        var response = await client.GetAsync("/api/admin/marketplace/base-url");

        // Assert
        response.StatusCode.ShouldBe(HttpStatusCode.Unauthorized);
    }

    [Fact(DisplayName = "When the caller lacks system settings, GetMarketplaceBaseUrl returns Forbidden.")]
    public async Task GetMarketplaceBaseUrl_User_ReturnsForbidden()
    {
        // Arrange
        await ResetStateAsync();
        using var client = await UserClient("market-url-user@test.com");

        // Act
        var response = await client.GetAsync("/api/admin/marketplace/base-url");

        // Assert
        response.StatusCode.ShouldBe(HttpStatusCode.Forbidden);
    }

    [Fact(DisplayName = "When the caller is an admin, GetMarketplaceBaseUrl returns Ok.")]
    public async Task GetMarketplaceBaseUrl_Admin_ReturnsOk()
    {
        // Arrange
        await ResetStateAsync();
        using var client = await AdminClient("market-url-admin@test.com");

        // Act
        var response = await client.GetAsync("/api/admin/marketplace/base-url");

        // Assert
        response.StatusCode.ShouldBe(HttpStatusCode.OK);
    }

    [Fact(DisplayName = "When a non-admin has only system settings, the caller can read and save the marketplace base URL.")]
    public async Task GetMarketplaceBaseUrl_ExtraPermission_CanReadAndSave()
    {
        // Arrange
        await ResetStateAsync();
        using var client = await ClientWithPermission("market-url-grant@test.com", "admin.system.settings");

        // Act
        var saved = await client.PutAsync("/api/admin/marketplace/base-url", Json("""{"baseUrl":"https://market.example.com/catalog"}"""));
        var read = await client.GetAsync("/api/admin/marketplace/base-url");
        var overview = await client.GetAsync("/api/plugins/overview");

        // Assert
        saved.StatusCode.ShouldBe(HttpStatusCode.OK);
        read.StatusCode.ShouldBe(HttpStatusCode.OK);
        (await read.Content.ReadAsStringAsync()).ShouldContain("https://market.example.com");
        overview.StatusCode.ShouldBe(HttpStatusCode.Forbidden);
    }

    [Fact(DisplayName = "When the site is private, anonymous GET marketplace base URL returns Unauthorized with the site access marker.")]
    public async Task GetMarketplaceBaseUrl_PrivateSiteAnonymous_ReturnsUnauthorized()
    {
        // Arrange
        await ResetStateAsync();
        await SetAllowPublicBrowsingAsync(false);

        // Act
        var response = await Factory.CreateClient().GetAsync("/api/admin/marketplace/base-url");

        // Assert
        AssertPrivateSiteDenied(response);
    }

    [Fact(DisplayName = "When the site is private, an admin GET marketplace base URL still returns Ok.")]
    public async Task GetMarketplaceBaseUrl_PrivateSiteAdmin_ReturnsOk()
    {
        // Arrange
        await ResetStateAsync();
        await SetAllowPublicBrowsingAsync(false);
        using var client = await AdminClient("market-url-private@test.com");

        // Act
        var response = await client.GetAsync("/api/admin/marketplace/base-url");

        // Assert
        response.StatusCode.ShouldBe(HttpStatusCode.OK);
    }
}
