using System.Net;
using PolyBucket.Api.Features.Federation.GetCatalog.Http;
using PolyBucket.Api.Middleware;
using PolyBucket.Database.Entities.Federation;
using Shouldly;

namespace PolyBucket.Api.Tests.Features.Federation.GetCatalogModel;

[Collection("TestCollection")]
public class GetCatalogModelIntegrationTests : FederationIntegrationTest
{
    public GetCatalogModelIntegrationTests(TestCollectionFixture testFixture) : base(testFixture)
    {
    }

    [Fact(DisplayName = "When no peer token is sent, GET catalog model returns Unauthorized.")]
    public async Task GetModel_NoToken_Returns401()
    {
        // Arrange
        await ResetStateAsync();
        await EnableFederationAsync();
        await SeedInstanceAsync();
        using var client = Factory.CreateClient();

        // Act
        var response = await client.GetAsync($"/api/federation/catalog/models/{Guid.NewGuid()}");

        // Assert
        response.StatusCode.ShouldBe(HttpStatusCode.Unauthorized);
    }

    [Fact(DisplayName = "When the peer is disabled, pending, or the audience does not match, GET catalog model returns Unauthorized.")]
    public async Task GetModel_InvalidPeer_Returns401()
    {
        // Arrange
        await ResetStateAsync();
        await EnableFederationAsync();
        var disabled = await SeedInstanceAsync(name: "Disabled", isEnabled: false);
        var pending = await SeedInstanceAsync(name: "Pending", baseUrl: "https://pending.example.com", status: FederationStatus.Pending);
        using var disabledClient = WithBearer(Factory.CreateClient(), await CreatePeerTokenAsync(disabled.Id));
        using var pendingClient = WithBearer(Factory.CreateClient(), await CreatePeerTokenAsync(pending.Id));
        using var wrongAudience = WithBearer(Factory.CreateClient(), await CreatePeerTokenAsync(Guid.NewGuid()));
        var url = $"/api/federation/catalog/models/{Guid.NewGuid()}";

        // Act
        var disabledResponse = await disabledClient.GetAsync(url);
        var pendingResponse = await pendingClient.GetAsync(url);
        var audienceResponse = await wrongAudience.GetAsync(url);

        // Assert
        disabledResponse.StatusCode.ShouldBe(HttpStatusCode.Unauthorized);
        pendingResponse.StatusCode.ShouldBe(HttpStatusCode.Unauthorized);
        audienceResponse.StatusCode.ShouldBe(HttpStatusCode.Unauthorized);
    }

    [Fact(DisplayName = "When federation is off, GET catalog model returns Forbidden.")]
    public async Task GetModel_FederationOff_Returns403()
    {
        // Arrange
        await ResetStateAsync();
        await EnableFederationAsync(enabled: false);

        // Act
        var response = await Factory.CreateClient().GetAsync($"/api/federation/catalog/models/{Guid.NewGuid()}");

        // Assert
        response.StatusCode.ShouldBe(HttpStatusCode.Forbidden);
    }

    [Fact(DisplayName = "When the instance name is missing, GET catalog model returns Service Unavailable.")]
    public async Task GetModel_MissingName_Returns503()
    {
        // Arrange
        await ResetStateAsync();
        await EnableFederationAsync(instanceName: "");

        // Act
        var response = await Factory.CreateClient().GetAsync($"/api/federation/catalog/models/{Guid.NewGuid()}");

        // Assert
        response.StatusCode.ShouldBe(HttpStatusCode.ServiceUnavailable);
    }

    [Fact(DisplayName = "When the model is public and local, GET catalog model returns its metadata.")]
    public async Task GetModel_PublicLocal_ReturnsDto()
    {
        // Arrange
        await ResetStateAsync();
        await EnableFederationAsync();
        var instance = await SeedInstanceAsync();
        var author = await CreateTestUser("catalog-model-author@test.com", Password);
        var model = await SeedCatalogModelAsync(author, "Public Gear", true, false, DateTime.UtcNow);
        using var client = WithBearer(Factory.CreateClient(), await CreatePeerTokenAsync(instance.Id));

        // Act
        var response = await client.GetAsync($"/api/federation/catalog/models/{model.Id}");

        // Assert
        response.StatusCode.ShouldBe(HttpStatusCode.OK);
        var body = await ReadAsync<CatalogModelDto>(response);
        body.Id.ShouldBe(model.Id.ToString());
        body.Name.ShouldBe("Public Gear");
    }

    [Fact(DisplayName = "When the model is private, federated, or unknown, GET catalog model returns Not Found.")]
    public async Task GetModel_PrivateFederatedOrUnknown_Returns404()
    {
        // Arrange
        await ResetStateAsync();
        await EnableFederationAsync();
        var instance = await SeedInstanceAsync();
        var author = await CreateTestUser("catalog-model-hidden@test.com", Password);
        var privateModel = await SeedCatalogModelAsync(author, "Private Gear", false, false, DateTime.UtcNow);
        var federatedModel = await SeedCatalogModelAsync(author, "Federated Gear", true, true, DateTime.UtcNow, remoteInstanceId: instance.Id.ToString());
        using var client = WithBearer(Factory.CreateClient(), await CreatePeerTokenAsync(instance.Id));

        // Act
        var privateResponse = await client.GetAsync($"/api/federation/catalog/models/{privateModel.Id}");
        var federatedResponse = await client.GetAsync($"/api/federation/catalog/models/{federatedModel.Id}");
        var unknownResponse = await client.GetAsync($"/api/federation/catalog/models/{Guid.NewGuid()}");

        // Assert
        privateResponse.StatusCode.ShouldBe(HttpStatusCode.NotFound);
        federatedResponse.StatusCode.ShouldBe(HttpStatusCode.NotFound);
        unknownResponse.StatusCode.ShouldBe(HttpStatusCode.NotFound);
    }

    [Fact(DisplayName = "When the site is private, a peer token can still GET catalog model.")]
    public async Task GetModel_PrivateSite_PeerTokenReturnsOk()
    {
        // Arrange
        await ResetStateAsync();
        await EnableFederationAsync(allowPublicBrowsing: false);
        var instance = await SeedInstanceAsync();
        var author = await CreateTestUser("catalog-model-private-site@test.com", Password);
        var model = await SeedCatalogModelAsync(author, "Public Gear", true, false, DateTime.UtcNow);
        using var client = WithBearer(Factory.CreateClient(), await CreatePeerTokenAsync(instance.Id));

        // Act
        var response = await client.GetAsync($"/api/federation/catalog/models/{model.Id}");

        // Assert
        response.StatusCode.ShouldBe(HttpStatusCode.OK);
        response.Headers.Contains(PrivateSiteAccessMiddleware.MarkerHeader).ShouldBeFalse();
    }
}
