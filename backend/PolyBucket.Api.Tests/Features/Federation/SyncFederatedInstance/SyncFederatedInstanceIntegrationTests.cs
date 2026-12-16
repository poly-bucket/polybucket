using System.Net;
using Microsoft.EntityFrameworkCore;
using PolyBucket.Api.Features.Federation.SyncFederatedInstance.Http;
using PolyBucket.Database.Entities.Federation;
using Shouldly;

namespace PolyBucket.Api.Tests.Features.Federation.SyncFederatedInstance;

[Collection("TestCollection")]
public class SyncFederatedInstanceIntegrationTests : FederationIntegrationTest
{
    public SyncFederatedInstanceIntegrationTests(TestCollectionFixture testFixture) : base(testFixture)
    {
    }

    [Fact(DisplayName = "When the caller is anonymous, POST sync returns Unauthorized.")]
    public async Task Sync_Anonymous_Returns401()
    {
        // Arrange
        await ResetStateAsync();
        await EnableFederationAsync();
        var instance = await SeedInstanceAsync();

        // Act
        var response = await Factory.CreateClient().PostAsync($"/api/federation/instances/{instance.Id}/sync", null);

        // Assert
        response.StatusCode.ShouldBe(HttpStatusCode.Unauthorized);
    }

    [Fact(DisplayName = "When the caller lacks system settings, POST sync returns Forbidden.")]
    public async Task Sync_User_Returns403()
    {
        // Arrange
        await ResetStateAsync();
        await EnableFederationAsync();
        var instance = await SeedInstanceAsync();
        using var client = await UserClient("sync-user@test.com");

        // Act
        var response = await client.PostAsync($"/api/federation/instances/{instance.Id}/sync", null);

        // Assert
        response.StatusCode.ShouldBe(HttpStatusCode.Forbidden);
    }

    [Fact(DisplayName = "When federation is off, POST sync returns Forbidden.")]
    public async Task Sync_FederationOff_Returns403()
    {
        // Arrange
        await ResetStateAsync();
        await EnableFederationAsync(enabled: false);
        var instance = await SeedInstanceAsync();
        using var client = await AdminClient("sync-off@test.com");

        // Act
        var response = await client.PostAsync($"/api/federation/instances/{instance.Id}/sync", null);

        // Assert
        response.StatusCode.ShouldBe(HttpStatusCode.Forbidden);
    }

    [Fact(DisplayName = "When the instance is unknown, POST sync returns Not Found.")]
    public async Task Sync_Unknown_Returns404()
    {
        // Arrange
        await ResetStateAsync();
        await EnableFederationAsync();
        using var client = await AdminClient("sync-missing@test.com");

        // Act
        var response = await client.PostAsync($"/api/federation/instances/{Guid.NewGuid()}/sync", null);

        // Assert
        response.StatusCode.ShouldBe(HttpStatusCode.NotFound);
    }

    [Fact(DisplayName = "When the instance is pending or has no peer token, POST sync returns Unprocessable Entity.")]
    public async Task Sync_NotReady_Returns422()
    {
        // Arrange
        await ResetStateAsync();
        await EnableFederationAsync();
        var pending = await SeedInstanceAsync(name: "Pending", status: FederationStatus.Pending, theirToken: "cipher");
        var noToken = await SeedInstanceAsync(name: "Active", baseUrl: "https://active.example.com", theirToken: null);
        using var client = await AdminClient("sync-not-ready@test.com");

        // Act
        var pendingResponse = await client.PostAsync($"/api/federation/instances/{pending.Id}/sync", null);
        var tokenResponse = await client.PostAsync($"/api/federation/instances/{noToken.Id}/sync", null);

        // Assert
        pendingResponse.StatusCode.ShouldBe(HttpStatusCode.UnprocessableEntity);
        tokenResponse.StatusCode.ShouldBe(HttpStatusCode.UnprocessableEntity);
    }

    [Fact(DisplayName = "When the peer token does not decrypt, POST sync returns Unprocessable Entity.")]
    public async Task Sync_BadCipher_Returns422()
    {
        // Arrange
        await ResetStateAsync();
        await EnableFederationAsync();
        var instance = await SeedInstanceAsync(theirToken: "not-a-token");
        using var client = await AdminClient("sync-cipher@test.com");

        // Act
        var response = await client.PostAsync($"/api/federation/instances/{instance.Id}/sync", null);

        // Assert
        response.StatusCode.ShouldBe(HttpStatusCode.UnprocessableEntity);
    }

    [Fact(DisplayName = "When the remote catalog request fails, POST sync returns Unprocessable Entity.")]
    public async Task Sync_CatalogFailure_Returns422()
    {
        // Arrange
        await ResetStateAsync();
        await EnableFederationAsync();
        var instance = await SeedInstanceAsync(theirToken: await EncryptTokenAsync("peer-jwt"));
        using var outbound = UseOutbound((_, _) => Task.FromResult(new HttpResponseMessage(HttpStatusCode.InternalServerError)));
        using var client = await AdminClient("sync-fail@test.com");

        // Act
        var response = await client.PostAsync($"/api/federation/instances/{instance.Id}/sync", null);

        // Assert
        response.StatusCode.ShouldBe(HttpStatusCode.UnprocessableEntity);
    }

    [Fact(DisplayName = "When the remote catalog returns a model, POST sync stages it.")]
    public async Task Sync_Catalog_StagesModel()
    {
        // Arrange
        await ResetStateAsync();
        await EnableFederationAsync();
        var remoteModelId = Guid.NewGuid();
        var instance = await SeedInstanceAsync(theirToken: await EncryptTokenAsync("peer-jwt"));
        using var outbound = UseOutbound((request, _) =>
        {
            if (request.RequestUri!.AbsolutePath.Contains("/federation/catalog", StringComparison.Ordinal))
            {
                return Task.FromResult(Json(HttpStatusCode.OK, CatalogJson(remoteModelId, "Staged Gear")));
            }

            return Task.FromResult(new HttpResponseMessage(HttpStatusCode.NotFound));
        });
        using var client = await AdminClient("sync-ok@test.com");

        // Act
        var response = await client.PostAsync($"/api/federation/instances/{instance.Id}/sync", null);

        // Assert
        response.StatusCode.ShouldBe(HttpStatusCode.OK);
        var body = await ReadAsync<SyncFederatedInstanceResponse>(response);
        body.DiscoveredCount.ShouldBe(1);
        body.ImportedCount.ShouldBe(0);
        DbContext.ChangeTracker.Clear();
        var staged = await DbContext.FederatedModels.SingleAsync();
        staged.RemoteModelId.ShouldBe(remoteModelId);
        staged.RemoteModelName.ShouldBe("Staged Gear");
        staged.FederatedInstanceId.ShouldBe(instance.Id);
    }
}
