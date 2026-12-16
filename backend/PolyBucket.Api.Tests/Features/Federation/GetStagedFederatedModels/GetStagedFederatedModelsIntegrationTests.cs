using System.Net;
using PolyBucket.Api.Features.Federation.GetStagedFederatedModels.Http;
using PolyBucket.Database.Entities.Federation;
using Shouldly;

namespace PolyBucket.Api.Tests.Features.Federation.GetStagedFederatedModels;

[Collection("TestCollection")]
public class GetStagedFederatedModelsIntegrationTests : FederationIntegrationTest
{
    public GetStagedFederatedModelsIntegrationTests(TestCollectionFixture testFixture) : base(testFixture)
    {
    }

    [Fact(DisplayName = "When the caller is anonymous, GET staged models returns Unauthorized.")]
    public async Task GetStaged_Anonymous_Returns401()
    {
        // Arrange
        await ResetStateAsync();
        await EnableFederationAsync(enabled: false);
        var instance = await SeedInstanceAsync();

        // Act
        var response = await Factory.CreateClient().GetAsync($"/api/federation/instances/{instance.Id}/catalog");

        // Assert
        response.StatusCode.ShouldBe(HttpStatusCode.Unauthorized);
    }

    [Fact(DisplayName = "When the caller lacks system settings, GET staged models returns Forbidden.")]
    public async Task GetStaged_User_Returns403()
    {
        // Arrange
        await ResetStateAsync();
        await EnableFederationAsync(enabled: false);
        var instance = await SeedInstanceAsync();
        using var client = await UserClient("staged-user@test.com");

        // Act
        var response = await client.GetAsync($"/api/federation/instances/{instance.Id}/catalog");

        // Assert
        response.StatusCode.ShouldBe(HttpStatusCode.Forbidden);
    }

    [Fact(DisplayName = "When the instance is unknown, GET staged models returns Not Found.")]
    public async Task GetStaged_Unknown_Returns404()
    {
        // Arrange
        await ResetStateAsync();
        await EnableFederationAsync(enabled: false);
        using var client = await AdminClient("staged-missing@test.com");

        // Act
        var response = await client.GetAsync($"/api/federation/instances/{Guid.NewGuid()}/catalog");

        // Assert
        response.StatusCode.ShouldBe(HttpStatusCode.NotFound);
    }

    [Fact(DisplayName = "When federation is off, GET staged models returns only incoming rows for that instance.")]
    public async Task GetStaged_FederationOff_ReturnsInstanceRows()
    {
        // Arrange
        await ResetStateAsync();
        await EnableFederationAsync(enabled: false);
        var instance = await SeedInstanceAsync(name: "Peer A");
        var other = await SeedInstanceAsync(name: "Peer B", baseUrl: "https://other.example.com");
        await SeedStagedAsync(instance.Id, "Gear", FederationDirection.Incoming);
        await SeedStagedAsync(instance.Id, "Outgoing", FederationDirection.Outgoing);
        await SeedStagedAsync(other.Id, "Other Gear", FederationDirection.Incoming);
        using var client = await AdminClient("staged-admin@test.com");

        // Act
        var response = await client.GetAsync($"/api/federation/instances/{instance.Id}/catalog");

        // Assert
        response.StatusCode.ShouldBe(HttpStatusCode.OK);
        var body = await ReadAsync<List<StagedFederatedModelDto>>(response);
        body.Select(item => item.RemoteModelName).ShouldBe(["Gear"]);
    }

    private async Task SeedStagedAsync(Guid instanceId, string name, FederationDirection direction)
    {
        DbContext.FederatedModels.Add(new FederatedModel
        {
            Id = Guid.NewGuid(),
            FederatedInstanceId = instanceId,
            Direction = direction,
            RemoteModelId = Guid.NewGuid(),
            RemoteModelName = name,
            RemoteUpdatedAt = DateTime.UtcNow,
            CreatedById = Guid.Empty,
            CreatedAt = DateTime.UtcNow
        });
        await DbContext.SaveChangesAsync();
    }
}
