using System.Net;
using Microsoft.EntityFrameworkCore;
using Shouldly;

namespace PolyBucket.Api.Tests.Features.Federation.DeleteFederatedInstance;

[Collection("TestCollection")]
public class DeleteFederatedInstanceIntegrationTests : FederationIntegrationTest
{
    public DeleteFederatedInstanceIntegrationTests(TestCollectionFixture testFixture) : base(testFixture)
    {
    }

    [Fact(DisplayName = "When the caller is anonymous, DELETE a federated instance returns Unauthorized.")]
    public async Task Delete_Anonymous_Returns401()
    {
        // Arrange
        await ResetStateAsync();
        await EnableFederationAsync();
        var instance = await SeedInstanceAsync();

        // Act
        var response = await Factory.CreateClient().DeleteAsync($"/api/federation/instances/{instance.Id}");

        // Assert
        response.StatusCode.ShouldBe(HttpStatusCode.Unauthorized);
    }

    [Fact(DisplayName = "When the caller lacks system settings, DELETE a federated instance returns Forbidden.")]
    public async Task Delete_User_Returns403()
    {
        // Arrange
        await ResetStateAsync();
        await EnableFederationAsync();
        var instance = await SeedInstanceAsync();
        using var client = await UserClient("delete-user@test.com");

        // Act
        var response = await client.DeleteAsync($"/api/federation/instances/{instance.Id}");

        // Assert
        response.StatusCode.ShouldBe(HttpStatusCode.Forbidden);
    }

    [Fact(DisplayName = "When federation is off, DELETE a federated instance returns Forbidden.")]
    public async Task Delete_FederationOff_Returns403()
    {
        // Arrange
        await ResetStateAsync();
        await EnableFederationAsync(enabled: false);
        var instance = await SeedInstanceAsync();
        using var client = await AdminClient("delete-off@test.com");

        // Act
        var response = await client.DeleteAsync($"/api/federation/instances/{instance.Id}");

        // Assert
        response.StatusCode.ShouldBe(HttpStatusCode.Forbidden);
    }

    [Fact(DisplayName = "When the instance is unknown, DELETE returns Not Found.")]
    public async Task Delete_Unknown_Returns404()
    {
        // Arrange
        await ResetStateAsync();
        await EnableFederationAsync();
        using var client = await AdminClient("delete-missing@test.com");

        // Act
        var response = await client.DeleteAsync($"/api/federation/instances/{Guid.NewGuid()}");

        // Assert
        response.StatusCode.ShouldBe(HttpStatusCode.NotFound);
    }

    [Fact(DisplayName = "When the instance id is malformed, DELETE returns Bad Request.")]
    public async Task Delete_MalformedId_Returns400()
    {
        // Arrange
        await ResetStateAsync();
        await EnableFederationAsync();
        using var client = await AdminClient("delete-bad@test.com");

        // Act
        var response = await client.DeleteAsync("/api/federation/instances/not-a-guid");

        // Assert
        response.StatusCode.ShouldBe(HttpStatusCode.BadRequest);
    }

    [Fact(DisplayName = "When the instance exists, DELETE returns No Content and removes the row.")]
    public async Task Delete_Existing_Returns204()
    {
        // Arrange
        await ResetStateAsync();
        await EnableFederationAsync();
        var instance = await SeedInstanceAsync();
        using var client = await AdminClient("delete-admin@test.com");

        // Act
        var response = await client.DeleteAsync($"/api/federation/instances/{instance.Id}");

        // Assert
        response.StatusCode.ShouldBe(HttpStatusCode.NoContent);
        DbContext.ChangeTracker.Clear();
        (await DbContext.FederatedInstances.AnyAsync(item => item.Id == instance.Id)).ShouldBeFalse();
    }
}
