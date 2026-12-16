using System.Net;
using PolyBucket.Api.Features.Federation.GetFederationHealth.Http;
using Shouldly;

namespace PolyBucket.Api.Tests.Features.Federation.GetFederationHealth;

[Collection("TestCollection")]
public class GetFederationHealthIntegrationTests : FederationIntegrationTest
{
    public GetFederationHealthIntegrationTests(TestCollectionFixture testFixture) : base(testFixture)
    {
    }

    [Fact(DisplayName = "When the caller is anonymous, GET federation health returns Unauthorized.")]
    public async Task GetHealth_Anonymous_Returns401()
    {
        // Arrange
        await ResetStateAsync();
        await EnableFederationAsync(enabled: false);
        var instance = await SeedInstanceAsync();

        // Act
        var response = await Factory.CreateClient().GetAsync($"/api/federation/health/{instance.Id}");

        // Assert
        response.StatusCode.ShouldBe(HttpStatusCode.Unauthorized);
    }

    [Fact(DisplayName = "When the caller lacks system settings, GET federation health returns Forbidden.")]
    public async Task GetHealth_User_Returns403()
    {
        // Arrange
        await ResetStateAsync();
        await EnableFederationAsync(enabled: false);
        var instance = await SeedInstanceAsync();
        using var client = await UserClient("health-user@test.com");

        // Act
        var response = await client.GetAsync($"/api/federation/health/{instance.Id}");

        // Assert
        response.StatusCode.ShouldBe(HttpStatusCode.Forbidden);
    }

    [Fact(DisplayName = "When the instance is unknown, GET federation health returns Not Found.")]
    public async Task GetHealth_Unknown_Returns404()
    {
        // Arrange
        await ResetStateAsync();
        await EnableFederationAsync(enabled: false);
        using var client = await AdminClient("health-missing@test.com");

        // Act
        var response = await client.GetAsync($"/api/federation/health/{Guid.NewGuid()}");

        // Assert
        response.StatusCode.ShouldBe(HttpStatusCode.NotFound);
    }

    [Fact(DisplayName = "When federation is off, an admin health check still returns OK for a reachable peer.")]
    public async Task GetHealth_FederationOff_ReturnsReachable()
    {
        // Arrange
        await ResetStateAsync();
        await EnableFederationAsync(enabled: false);
        var instance = await SeedInstanceAsync(name: "Peer");
        using var outbound = UseOutbound((request, _) =>
        {
            if (request.RequestUri!.AbsolutePath.EndsWith("/.well-known/polybucket", StringComparison.Ordinal))
            {
                return Task.FromResult(Json(HttpStatusCode.OK, WellKnownJson()));
            }

            return Task.FromResult(new HttpResponseMessage(HttpStatusCode.NotFound));
        });
        using var client = await AdminClient("health-admin@test.com");

        // Act
        var response = await client.GetAsync($"/api/federation/health/{instance.Id}");

        // Assert
        response.StatusCode.ShouldBe(HttpStatusCode.OK);
        var body = await ReadAsync<FederationHealthResponse>(response);
        body.InstanceName.ShouldBe("Peer");
        body.IsReachable.ShouldBeTrue();
    }
}
