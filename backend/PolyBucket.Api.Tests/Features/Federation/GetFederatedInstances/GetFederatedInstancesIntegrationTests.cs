using System.Net;
using PolyBucket.Api.Features.Federation.GetFederatedInstances.Http;
using PolyBucket.Api.Middleware;
using Shouldly;

namespace PolyBucket.Api.Tests.Features.Federation.GetFederatedInstances;

[Collection("TestCollection")]
public class GetFederatedInstancesIntegrationTests : FederationIntegrationTest
{
    public GetFederatedInstancesIntegrationTests(TestCollectionFixture testFixture) : base(testFixture)
    {
    }

    [Fact(DisplayName = "When the caller is anonymous, GET /api/federation/instances returns Unauthorized.")]
    public async Task GetInstances_Anonymous_Returns401()
    {
        // Arrange
        await ResetStateAsync();
        await EnableFederationAsync(enabled: false);

        // Act
        var response = await Factory.CreateClient().GetAsync("/api/federation/instances");

        // Assert
        response.StatusCode.ShouldBe(HttpStatusCode.Unauthorized);
    }

    [Fact(DisplayName = "When the caller lacks system settings, GET instances returns Forbidden.")]
    public async Task GetInstances_User_Returns403()
    {
        // Arrange
        await ResetStateAsync();
        await EnableFederationAsync(enabled: false);
        using var client = await UserClient("instances-user@test.com");

        // Act
        var response = await client.GetAsync("/api/federation/instances");

        // Assert
        response.StatusCode.ShouldBe(HttpStatusCode.Forbidden);
    }

    [Fact(DisplayName = "When federation is off, an admin GET instances still returns the stored peers.")]
    public async Task GetInstances_FederationOff_Returns200()
    {
        // Arrange
        await ResetStateAsync();
        await EnableFederationAsync(enabled: false);
        await SeedInstanceAsync(name: "Stored Peer");
        using var client = await AdminClient("instances-admin@test.com");

        // Act
        var response = await client.GetAsync("/api/federation/instances");

        // Assert
        response.StatusCode.ShouldBe(HttpStatusCode.OK);
        var body = await ReadAsync<List<FederatedInstanceDto>>(response);
        body.ShouldContain(instance => instance.Name == "Stored Peer");
    }

    [Fact(DisplayName = "When the site is private, anonymous GET instances returns Unauthorized with the site marker.")]
    public async Task GetInstances_PrivateSite_AnonymousReturns401()
    {
        // Arrange
        await ResetStateAsync();
        await EnableFederationAsync(enabled: false, allowPublicBrowsing: false);

        // Act
        var response = await Factory.CreateClient().GetAsync("/api/federation/instances");

        // Assert
        response.StatusCode.ShouldBe(HttpStatusCode.Unauthorized);
        response.Headers.GetValues(PrivateSiteAccessMiddleware.MarkerHeader).Single()
            .ShouldBe(PrivateSiteAccessMiddleware.MarkerValue);
    }
}
