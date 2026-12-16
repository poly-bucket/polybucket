using System.Net;
using System.Net.Http.Json;
using Microsoft.EntityFrameworkCore;
using PolyBucket.Database.Entities.Federation;
using Shouldly;

namespace PolyBucket.Api.Tests.Features.Federation.UpdateFederatedInstance;

[Collection("TestCollection")]
public class UpdateFederatedInstanceIntegrationTests : FederationIntegrationTest
{
    public UpdateFederatedInstanceIntegrationTests(TestCollectionFixture testFixture) : base(testFixture)
    {
    }

    [Fact(DisplayName = "When the caller is anonymous, PUT a federated instance returns Unauthorized.")]
    public async Task Update_Anonymous_Returns401()
    {
        // Arrange
        await ResetStateAsync();
        await EnableFederationAsync();
        var instance = await SeedInstanceAsync();

        // Act
        var response = await Factory.CreateClient().PutAsJsonAsync($"/api/federation/instances/{instance.Id}", new { name = "Next" });

        // Assert
        response.StatusCode.ShouldBe(HttpStatusCode.Unauthorized);
    }

    [Fact(DisplayName = "When the caller lacks system settings, PUT a federated instance returns Forbidden.")]
    public async Task Update_User_Returns403()
    {
        // Arrange
        await ResetStateAsync();
        await EnableFederationAsync();
        var instance = await SeedInstanceAsync();
        using var client = await UserClient("update-user@test.com");

        // Act
        var response = await client.PutAsJsonAsync($"/api/federation/instances/{instance.Id}", new { name = "Next" });

        // Assert
        response.StatusCode.ShouldBe(HttpStatusCode.Forbidden);
    }

    [Fact(DisplayName = "When federation is off, PUT a federated instance returns Forbidden.")]
    public async Task Update_FederationOff_Returns403()
    {
        // Arrange
        await ResetStateAsync();
        await EnableFederationAsync(enabled: false);
        var instance = await SeedInstanceAsync();
        using var client = await AdminClient("update-off@test.com");

        // Act
        var response = await client.PutAsJsonAsync($"/api/federation/instances/{instance.Id}", new { name = "Next" });

        // Assert
        response.StatusCode.ShouldBe(HttpStatusCode.Forbidden);
    }

    [Fact(DisplayName = "When the instance is unknown, PUT returns Not Found.")]
    public async Task Update_Unknown_Returns404()
    {
        // Arrange
        await ResetStateAsync();
        await EnableFederationAsync();
        using var client = await AdminClient("update-missing@test.com");

        // Act
        var response = await client.PutAsJsonAsync($"/api/federation/instances/{Guid.NewGuid()}", new { name = "Next" });

        // Assert
        response.StatusCode.ShouldBe(HttpStatusCode.NotFound);
    }

    [Fact(DisplayName = "When the URL, sync mode, or sync interval is invalid, PUT returns Bad Request.")]
    public async Task Update_InvalidFields_Return400()
    {
        // Arrange
        await ResetStateAsync();
        await EnableFederationAsync();
        var instance = await SeedInstanceAsync();
        using var client = await AdminClient("update-bad@test.com");

        // Act
        var badUrl = await client.PutAsJsonAsync($"/api/federation/instances/{instance.Id}", new { baseUrl = "peer.example.com" });
        var badMode = await client.PutAsJsonAsync($"/api/federation/instances/{instance.Id}", new { syncMode = "Nope" });
        var badInterval = await client.PutAsJsonAsync($"/api/federation/instances/{instance.Id}", new { syncInterval = "Hourly" });

        // Assert
        badUrl.StatusCode.ShouldBe(HttpStatusCode.BadRequest);
        badMode.StatusCode.ShouldBe(HttpStatusCode.BadRequest);
        badInterval.StatusCode.ShouldBe(HttpStatusCode.BadRequest);
    }

    [Fact(DisplayName = "When fields are omitted, PUT keeps the stored values.")]
    public async Task Update_OmittedFields_StayStored()
    {
        // Arrange
        await ResetStateAsync();
        await EnableFederationAsync();
        var instance = await SeedInstanceAsync(description: "Keep me");
        using var client = await AdminClient("update-keep@test.com");

        // Act
        var response = await client.PutAsJsonAsync($"/api/federation/instances/{instance.Id}", new { name = "Renamed" });

        // Assert
        response.StatusCode.ShouldBe(HttpStatusCode.OK);
        DbContext.ChangeTracker.Clear();
        var stored = await DbContext.FederatedInstances.SingleAsync(item => item.Id == instance.Id);
        stored.Name.ShouldBe("Renamed");
        stored.Description.ShouldBe("Keep me");
        stored.BaseUrl.ShouldBe(instance.BaseUrl);
    }

    [Fact(DisplayName = "When the sync interval is blank, PUT clears it.")]
    public async Task Update_BlankInterval_ClearsInterval()
    {
        // Arrange
        await ResetStateAsync();
        await EnableFederationAsync();
        var instance = await SeedInstanceAsync(syncInterval: SyncInterval.Daily);
        using var client = await AdminClient("update-interval@test.com");

        // Act
        var response = await client.PutAsJsonAsync($"/api/federation/instances/{instance.Id}", new { syncInterval = "" });

        // Assert
        response.StatusCode.ShouldBe(HttpStatusCode.OK);
        DbContext.ChangeTracker.Clear();
        (await DbContext.FederatedInstances.SingleAsync(item => item.Id == instance.Id)).SyncInterval.ShouldBeNull();
    }

    [Fact(DisplayName = "When the update succeeds, UpdatedById is the caller.")]
    public async Task Update_Success_SetsUpdatedBy()
    {
        // Arrange
        await ResetStateAsync();
        await EnableFederationAsync();
        var instance = await SeedInstanceAsync();
        var (client, user) = await AdminClientWithUser("update-owner@test.com");
        using (client)
        {
            // Act
            var response = await client.PutAsJsonAsync($"/api/federation/instances/{instance.Id}", new { name = "Owned" });

            // Assert
            response.StatusCode.ShouldBe(HttpStatusCode.OK);
            DbContext.ChangeTracker.Clear();
            (await DbContext.FederatedInstances.SingleAsync(item => item.Id == instance.Id)).UpdatedById.ShouldBe(user.Id);
        }
    }
}
