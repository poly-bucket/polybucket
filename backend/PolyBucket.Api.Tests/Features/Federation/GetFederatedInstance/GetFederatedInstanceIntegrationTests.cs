using System.Net;
using PolyBucket.Api.Features.Federation.GetFederatedInstance.Http;
using Shouldly;

namespace PolyBucket.Api.Tests.Features.Federation.GetFederatedInstance;

[Collection("TestCollection")]
public class GetFederatedInstanceIntegrationTests : FederationIntegrationTest
{
    public GetFederatedInstanceIntegrationTests(TestCollectionFixture testFixture) : base(testFixture)
    {
    }

    [Fact(DisplayName = "When the caller is anonymous, GET a federated instance returns Unauthorized.")]
    public async Task GetInstance_Anonymous_Returns401()
    {
        // Arrange
        await ResetStateAsync();
        await EnableFederationAsync(enabled: false);
        var instance = await SeedInstanceAsync();

        // Act
        var response = await Factory.CreateClient().GetAsync($"/api/federation/instances/{instance.Id}");

        // Assert
        response.StatusCode.ShouldBe(HttpStatusCode.Unauthorized);
    }

    [Fact(DisplayName = "When the caller lacks system settings, GET a federated instance returns Forbidden.")]
    public async Task GetInstance_User_Returns403()
    {
        // Arrange
        await ResetStateAsync();
        await EnableFederationAsync(enabled: false);
        var instance = await SeedInstanceAsync();
        using var client = await UserClient("instance-user@test.com");

        // Act
        var response = await client.GetAsync($"/api/federation/instances/{instance.Id}");

        // Assert
        response.StatusCode.ShouldBe(HttpStatusCode.Forbidden);
    }

    [Fact(DisplayName = "When federation is off, an admin can still read one instance.")]
    public async Task GetInstance_FederationOff_Returns200()
    {
        // Arrange
        await ResetStateAsync();
        await EnableFederationAsync(enabled: false);
        var instance = await SeedInstanceAsync(name: "Stored Peer");
        using var client = await AdminClient("instance-admin@test.com");

        // Act
        var response = await client.GetAsync($"/api/federation/instances/{instance.Id}");

        // Assert
        response.StatusCode.ShouldBe(HttpStatusCode.OK);
        (await ReadAsync<FederatedInstanceDetailDto>(response)).Name.ShouldBe("Stored Peer");
    }

    [Fact(DisplayName = "When the instance id is unknown, GET returns Not Found.")]
    public async Task GetInstance_Unknown_Returns404()
    {
        // Arrange
        await ResetStateAsync();
        await EnableFederationAsync(enabled: false);
        using var client = await AdminClient("instance-missing@test.com");

        // Act
        var response = await client.GetAsync($"/api/federation/instances/{Guid.NewGuid()}");

        // Assert
        response.StatusCode.ShouldBe(HttpStatusCode.NotFound);
    }
}
