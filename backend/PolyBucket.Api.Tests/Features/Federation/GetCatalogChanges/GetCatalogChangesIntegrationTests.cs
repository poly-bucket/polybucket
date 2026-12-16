using System.Net;
using System.Net.Http.Headers;
using PolyBucket.Api.Features.Federation.GetCatalogChanges.Http;
using PolyBucket.Database.Entities.Federation;
using Shouldly;

namespace PolyBucket.Api.Tests.Features.Federation.GetCatalogChanges;

[Collection("TestCollection")]
public class GetCatalogChangesIntegrationTests : FederationIntegrationTest
{
    public GetCatalogChangesIntegrationTests(TestCollectionFixture testFixture) : base(testFixture)
    {
    }

    [Fact(DisplayName = "When the peer token is missing, disabled, pending, or for another audience, GET changes returns Unauthorized.")]
    public async Task GetChanges_InvalidPeer_Returns401()
    {
        // Arrange
        await ResetStateAsync();
        await EnableFederationAsync();
        var disabled = await SeedInstanceAsync(name: "Disabled", isEnabled: false);
        var pending = await SeedInstanceAsync(name: "Pending", baseUrl: "https://pending.example.com", status: FederationStatus.Pending);
        var active = await SeedInstanceAsync(name: "Active", baseUrl: "https://active.example.com");
        using var anonymous = Factory.CreateClient();
        using var disabledClient = WithBearer(Factory.CreateClient(), await CreatePeerTokenAsync(disabled.Id));
        using var pendingClient = WithBearer(Factory.CreateClient(), await CreatePeerTokenAsync(pending.Id));
        using var wrongAudience = WithBearer(Factory.CreateClient(), await CreatePeerTokenAsync(Guid.NewGuid()));

        // Act
        var anonymousResponse = await anonymous.GetAsync("/api/federation/catalog/changes?since=2026-01-01T00:00:00Z");
        var disabledResponse = await disabledClient.GetAsync("/api/federation/catalog/changes?since=2026-01-01T00:00:00Z");
        var pendingResponse = await pendingClient.GetAsync("/api/federation/catalog/changes?since=2026-01-01T00:00:00Z");
        var audienceResponse = await wrongAudience.GetAsync("/api/federation/catalog/changes?since=2026-01-01T00:00:00Z");

        // Assert
        anonymousResponse.StatusCode.ShouldBe(HttpStatusCode.Unauthorized);
        disabledResponse.StatusCode.ShouldBe(HttpStatusCode.Unauthorized);
        pendingResponse.StatusCode.ShouldBe(HttpStatusCode.Unauthorized);
        audienceResponse.StatusCode.ShouldBe(HttpStatusCode.Unauthorized);
        active.IsEnabled.ShouldBeTrue();
    }

    [Fact(DisplayName = "When federation is off, GET changes returns Forbidden.")]
    public async Task GetChanges_FederationOff_Returns403()
    {
        // Arrange
        await ResetStateAsync();
        await EnableFederationAsync(enabled: false);

        // Act
        var response = await Factory.CreateClient().GetAsync("/api/federation/catalog/changes?since=2026-01-01T00:00:00Z");

        // Assert
        response.StatusCode.ShouldBe(HttpStatusCode.Forbidden);
    }

    [Fact(DisplayName = "When the instance name is missing, GET changes returns Service Unavailable.")]
    public async Task GetChanges_MissingName_Returns503()
    {
        // Arrange
        await ResetStateAsync();
        await EnableFederationAsync(instanceName: "");

        // Act
        var response = await Factory.CreateClient().GetAsync("/api/federation/catalog/changes?since=2026-01-01T00:00:00Z");

        // Assert
        response.StatusCode.ShouldBe(HttpStatusCode.ServiceUnavailable);
    }

    [Fact(DisplayName = "GET changes reports created and updated public models and omits private and federated models.")]
    public async Task GetChanges_Since_ReportsCreatedAndUpdated()
    {
        // Arrange
        await ResetStateAsync();
        await EnableFederationAsync();
        var instance = await SeedInstanceAsync();
        var author = await CreateTestUser("changes-author@test.com", Password);
        var since = DateTime.UtcNow.AddHours(-1);
        var created = await SeedCatalogModelAsync(author, "Created", true, false, DateTime.UtcNow.AddMinutes(-20));
        var updated = await SeedCatalogModelAsync(author, "Updated", true, false, since.AddDays(-3), DateTime.UtcNow.AddMinutes(-10));
        await SeedCatalogModelAsync(author, "Private", false, false, DateTime.UtcNow.AddMinutes(-10));
        await SeedCatalogModelAsync(author, "Federated", true, true, DateTime.UtcNow.AddMinutes(-10), remoteInstanceId: instance.Id.ToString());
        using var client = WithBearer(Factory.CreateClient(), await CreatePeerTokenAsync(instance.Id));

        // Act
        var response = await client.GetAsync($"/api/federation/catalog/changes?since={Uri.EscapeDataString(since.ToString("o"))}");

        // Assert
        response.StatusCode.ShouldBe(HttpStatusCode.OK);
        var body = await ReadAsync<CatalogChangesResponse>(response);
        body.NewModels.ShouldBe(1);
        body.UpdatedModels.ShouldBe(1);
        body.Models.Single(change => change.Id == created.Id.ToString()).Action.ShouldBe("created");
        body.Models.Single(change => change.Id == updated.Id.ToString()).Action.ShouldBe("updated");
        body.Models.ShouldNotContain(change => change.Id != created.Id.ToString() && change.Id != updated.Id.ToString());
    }

    [Fact(DisplayName = "When since is omitted, GET changes includes public models from the default date.")]
    public async Task GetChanges_OmittedSince_IncludesPublicModels()
    {
        // Arrange
        await ResetStateAsync();
        await EnableFederationAsync();
        var instance = await SeedInstanceAsync();
        var author = await CreateTestUser("changes-default@test.com", Password);
        var model = await SeedCatalogModelAsync(author, "Public Gear", true, false, DateTime.UtcNow);
        using var client = WithBearer(Factory.CreateClient(), await CreatePeerTokenAsync(instance.Id));

        // Act
        var response = await client.GetAsync("/api/federation/catalog/changes");

        // Assert
        response.StatusCode.ShouldBe(HttpStatusCode.OK);
        var body = await ReadAsync<CatalogChangesResponse>(response);
        body.Models.ShouldContain(change => change.Id == model.Id.ToString() && change.Action == "created");
    }
}
