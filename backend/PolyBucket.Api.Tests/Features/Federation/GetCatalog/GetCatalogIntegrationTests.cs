using System.Net;
using PolyBucket.Api.Features.Federation.GetCatalog.Http;
using PolyBucket.Api.Middleware;
using PolyBucket.Database.Entities.Federation;
using Shouldly;

namespace PolyBucket.Api.Tests.Features.Federation.GetCatalog;

[Collection("TestCollection")]
public class GetCatalogIntegrationTests : FederationIntegrationTest
{
    public GetCatalogIntegrationTests(TestCollectionFixture testFixture) : base(testFixture)
    {
    }

    [Fact(DisplayName = "When no peer token is sent, GET /api/federation/catalog returns Unauthorized.")]
    public async Task GetCatalog_NoToken_Returns401()
    {
        // Arrange
        await ResetStateAsync();
        await EnableFederationAsync();
        await SeedInstanceAsync();
        using var client = Factory.CreateClient();

        // Act
        var response = await client.GetAsync("/api/federation/catalog");

        // Assert
        response.StatusCode.ShouldBe(HttpStatusCode.Unauthorized);
    }

    [Fact(DisplayName = "When the bearer prefix is missing, GET catalog returns Unauthorized.")]
    public async Task GetCatalog_MissingBearerPrefix_Returns401()
    {
        // Arrange
        await ResetStateAsync();
        await EnableFederationAsync();
        var instance = await SeedInstanceAsync();
        var token = await CreatePeerTokenAsync(instance.Id);
        using var client = WithRawAuthorization(Factory.CreateClient(), token);

        // Act
        var response = await client.GetAsync("/api/federation/catalog");

        // Assert
        response.StatusCode.ShouldBe(HttpStatusCode.Unauthorized);
    }

    [Fact(DisplayName = "When the peer is disabled, pending, or the audience does not match, GET catalog returns Unauthorized.")]
    public async Task GetCatalog_InvalidPeer_Returns401()
    {
        // Arrange
        await ResetStateAsync();
        await EnableFederationAsync();
        var disabled = await SeedInstanceAsync(name: "Disabled", isEnabled: false);
        var pending = await SeedInstanceAsync(name: "Pending", baseUrl: "https://pending.example.com", status: FederationStatus.Pending);
        var active = await SeedInstanceAsync(name: "Active", baseUrl: "https://active.example.com");
        using var disabledClient = WithBearer(Factory.CreateClient(), await CreatePeerTokenAsync(disabled.Id));
        using var pendingClient = WithBearer(Factory.CreateClient(), await CreatePeerTokenAsync(pending.Id));
        using var wrongAudience = WithBearer(Factory.CreateClient(), await CreatePeerTokenAsync(Guid.NewGuid()));

        // Act
        var disabledResponse = await disabledClient.GetAsync("/api/federation/catalog");
        var pendingResponse = await pendingClient.GetAsync("/api/federation/catalog");
        var audienceResponse = await wrongAudience.GetAsync("/api/federation/catalog");

        // Assert
        disabledResponse.StatusCode.ShouldBe(HttpStatusCode.Unauthorized);
        pendingResponse.StatusCode.ShouldBe(HttpStatusCode.Unauthorized);
        audienceResponse.StatusCode.ShouldBe(HttpStatusCode.Unauthorized);
        active.Id.ShouldNotBe(Guid.Empty);
    }

    [Fact(DisplayName = "When federation is off, GET catalog returns Forbidden.")]
    public async Task GetCatalog_FederationOff_Returns403()
    {
        // Arrange
        await ResetStateAsync();
        await EnableFederationAsync(enabled: false);
        using var client = Factory.CreateClient();

        // Act
        var response = await client.GetAsync("/api/federation/catalog");

        // Assert
        response.StatusCode.ShouldBe(HttpStatusCode.Forbidden);
    }

    [Fact(DisplayName = "When the instance name is missing, GET catalog returns Service Unavailable.")]
    public async Task GetCatalog_MissingName_Returns503()
    {
        // Arrange
        await ResetStateAsync();
        await EnableFederationAsync(instanceName: "");
        using var client = Factory.CreateClient();

        // Act
        var response = await client.GetAsync("/api/federation/catalog");

        // Assert
        response.StatusCode.ShouldBe(HttpStatusCode.ServiceUnavailable);
    }

    [Fact(DisplayName = "When the peer token is valid, GET catalog returns public local models and omits private and federated models.")]
    public async Task GetCatalog_ValidToken_OmitsPrivateAndFederated()
    {
        // Arrange
        await ResetStateAsync();
        await EnableFederationAsync();
        var instance = await SeedInstanceAsync();
        var author = await CreateTestUser("catalog-author@test.com", Password);
        var now = DateTime.UtcNow;
        await SeedCatalogModelAsync(author, "Public Gear", true, false, now);
        await SeedCatalogModelAsync(author, "Private Gear", false, false, now);
        await SeedCatalogModelAsync(author, "Federated Gear", true, true, now, remoteInstanceId: instance.Id.ToString());
        using var client = WithBearer(Factory.CreateClient(), await CreatePeerTokenAsync(instance.Id));

        // Act
        var response = await client.GetAsync("/api/federation/catalog");

        // Assert
        response.StatusCode.ShouldBe(HttpStatusCode.OK);
        var body = await ReadAsync<CatalogResponse>(response);
        body.Models.Select(model => model.Name).ShouldBe(["Public Gear"]);
        body.TotalModels.ShouldBe(1);
    }

    [Fact(DisplayName = "When page and pageSize are zero, GET catalog clamps them and writes the clamped page headers.")]
    public async Task GetCatalog_PageZero_ClampsHeaders()
    {
        // Arrange
        await ResetStateAsync();
        await EnableFederationAsync();
        var instance = await SeedInstanceAsync();
        var author = await CreateTestUser("catalog-page@test.com", Password);
        await SeedCatalogModelAsync(author, "Public Gear", true, false, DateTime.UtcNow);
        using var client = WithBearer(Factory.CreateClient(), await CreatePeerTokenAsync(instance.Id));

        // Act
        var response = await client.GetAsync("/api/federation/catalog?page=0&pageSize=0");

        // Assert
        response.StatusCode.ShouldBe(HttpStatusCode.OK);
        Header(response, "X-Page").ShouldBe("1");
        Header(response, "X-Page-Size").ShouldBe("50");
        Header(response, "X-Total-Count").ShouldBe("1");
        Header(response, "X-Total-Pages").ShouldBe("1");
        (await ReadAsync<CatalogResponse>(response)).Page.ShouldBe(1);
    }

    [Fact(DisplayName = "When since is set, GET catalog omits older models.")]
    public async Task GetCatalog_Since_OmitsOlderModels()
    {
        // Arrange
        await ResetStateAsync();
        await EnableFederationAsync();
        var instance = await SeedInstanceAsync();
        var author = await CreateTestUser("catalog-since@test.com", Password);
        var since = DateTime.UtcNow.AddHours(-1);
        await SeedCatalogModelAsync(author, "Old Gear", true, false, since.AddDays(-2), since.AddDays(-2));
        await SeedCatalogModelAsync(author, "New Gear", true, false, DateTime.UtcNow);
        using var client = WithBearer(Factory.CreateClient(), await CreatePeerTokenAsync(instance.Id));

        // Act
        var response = await client.GetAsync($"/api/federation/catalog?since={Uri.EscapeDataString(since.ToString("o"))}");

        // Assert
        response.StatusCode.ShouldBe(HttpStatusCode.OK);
        var body = await ReadAsync<CatalogResponse>(response);
        body.Models.Select(model => model.Name).ShouldBe(["New Gear"]);
    }

    [Fact(DisplayName = "When the site is private, a peer token can still GET catalog.")]
    public async Task GetCatalog_PrivateSite_PeerTokenReturnsOk()
    {
        // Arrange
        await ResetStateAsync();
        await EnableFederationAsync(allowPublicBrowsing: false);
        var instance = await SeedInstanceAsync();
        var author = await CreateTestUser("catalog-private-site@test.com", Password);
        await SeedCatalogModelAsync(author, "Public Gear", true, false, DateTime.UtcNow);
        using var client = WithBearer(Factory.CreateClient(), await CreatePeerTokenAsync(instance.Id));

        // Act
        var response = await client.GetAsync("/api/federation/catalog");

        // Assert
        response.StatusCode.ShouldBe(HttpStatusCode.OK);
        response.Headers.Contains(PrivateSiteAccessMiddleware.MarkerHeader).ShouldBeFalse();
    }

    private static string Header(HttpResponseMessage response, string name) =>
        response.Headers.GetValues(name).Single();
}
