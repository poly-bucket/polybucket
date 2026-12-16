using System.Net;
using System.Net.Http.Json;
using Microsoft.EntityFrameworkCore;
using PolyBucket.Api.Features.Federation.CreateFederatedInstance.Http;
using PolyBucket.Database.Entities.Federation;
using Shouldly;

namespace PolyBucket.Api.Tests.Features.Federation.CreateFederatedInstance;

[Collection("TestCollection")]
public class CreateFederatedInstanceIntegrationTests : FederationIntegrationTest
{
    public CreateFederatedInstanceIntegrationTests(TestCollectionFixture testFixture) : base(testFixture)
    {
    }

    [Fact(DisplayName = "When the caller is anonymous, POST /api/federation/instances returns Unauthorized.")]
    public async Task Create_Anonymous_Returns401()
    {
        // Arrange
        await ResetStateAsync();
        await EnableFederationAsync();

        // Act
        var response = await Factory.CreateClient().PostAsJsonAsync("/api/federation/instances", Body());

        // Assert
        response.StatusCode.ShouldBe(HttpStatusCode.Unauthorized);
    }

    [Fact(DisplayName = "When the caller lacks system settings, POST instances returns Forbidden.")]
    public async Task Create_User_Returns403()
    {
        // Arrange
        await ResetStateAsync();
        await EnableFederationAsync();
        using var client = await UserClient("create-user@test.com");

        // Act
        var response = await client.PostAsJsonAsync("/api/federation/instances", Body());

        // Assert
        response.StatusCode.ShouldBe(HttpStatusCode.Forbidden);
    }

    [Fact(DisplayName = "When federation is off, POST instances returns Forbidden.")]
    public async Task Create_FederationOff_Returns403()
    {
        // Arrange
        await ResetStateAsync();
        await EnableFederationAsync(enabled: false);
        using var client = await AdminClient("create-off@test.com");

        // Act
        var response = await client.PostAsJsonAsync("/api/federation/instances", Body());

        // Assert
        response.StatusCode.ShouldBe(HttpStatusCode.Forbidden);
    }

    [Fact(DisplayName = "When the name, URL, or URL format is invalid, POST instances returns Bad Request.")]
    public async Task Create_InvalidFields_Return400()
    {
        // Arrange
        await ResetStateAsync();
        await EnableFederationAsync();
        using var client = await AdminClient("create-bad@test.com");

        // Act
        var blankName = await client.PostAsJsonAsync("/api/federation/instances", Body(name: " "));
        var blankUrl = await client.PostAsJsonAsync("/api/federation/instances", Body(url: " "));
        var relativeUrl = await client.PostAsJsonAsync("/api/federation/instances", Body(url: "peer.example.com"));

        // Assert
        blankName.StatusCode.ShouldBe(HttpStatusCode.BadRequest);
        blankUrl.StatusCode.ShouldBe(HttpStatusCode.BadRequest);
        relativeUrl.StatusCode.ShouldBe(HttpStatusCode.BadRequest);
    }

    [Fact(DisplayName = "When the body is valid, POST instances stores a pending peer and trims the base URL.")]
    public async Task Create_Valid_StoresPendingInstance()
    {
        // Arrange
        await ResetStateAsync();
        await EnableFederationAsync();
        using var client = await AdminClient("create-admin@test.com");

        // Act
        var response = await client.PostAsJsonAsync("/api/federation/instances", Body(url: "https://peer.example.com/"));

        // Assert
        response.StatusCode.ShouldBe(HttpStatusCode.Created);
        var body = await ReadAsync<CreateFederatedInstanceResponse>(response);
        body.Status.ShouldBe(FederationStatus.Pending.ToString());
        body.BaseUrl.ShouldBe("https://peer.example.com");
        DbContext.ChangeTracker.Clear();
        var stored = await DbContext.FederatedInstances.SingleAsync();
        stored.BaseUrl.ShouldBe("https://peer.example.com");
        stored.Status.ShouldBe(FederationStatus.Pending);
        stored.IsEnabled.ShouldBeTrue();
    }

    private static object Body(string name = "Peer", string url = "https://peer.example.com") => new
    {
        name,
        baseUrl = url,
        description = "A peer"
    };
}
