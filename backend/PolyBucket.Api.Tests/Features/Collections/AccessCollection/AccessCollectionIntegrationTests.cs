using System.Net;
using System.Net.Http.Json;
using Shouldly;
using Xunit;

namespace PolyBucket.Api.Tests.Features.Collections.AccessCollection;

[Collection("TestCollection")]
public class AccessCollectionIntegrationTests : CollectionsIntegrationTest
{
    public AccessCollectionIntegrationTests(TestCollectionFixture testFixture) : base(testFixture)
    {
    }

    [Fact(DisplayName = "When a public collection is opened, POST /api/collections/{id}/access returns Ok and omits the password hash.")]
    public async Task Access_Public_ReturnsOkWithoutHash()
    {
        // Arrange
        await ResetStateAsync();
        var owner = await CreateTestUser("access-public@test.com", Password);
        var collection = await SeedCollectionAsync(owner.Id, "Public Set", CollectionVisibility.Public, "stored-hash-value");
        using var client = Factory.CreateClient();

        // Act
        var response = await client.PostAsJsonAsync($"/api/collections/{collection.Id}/access", new { collectionId = collection.Id });

        // Assert
        response.StatusCode.ShouldBe(HttpStatusCode.OK);
        var body = await response.Content.ReadAsStringAsync();
        body.ShouldNotContain("passwordHash");
        body.ShouldNotContain("stored-hash-value");
        body.ShouldContain("Public Set");
    }

    [Fact(DisplayName = "When another user opens a private collection, POST /api/collections/{id}/access returns NotFound.")]
    public async Task Access_PrivateOtherUser_ReturnsNotFound()
    {
        // Arrange
        await ResetStateAsync();
        var owner = await CreateTestUser("access-owner@test.com", Password);
        var collection = await SeedCollectionAsync(owner.Id, "Private Set", CollectionVisibility.Private);
        var (client, _) = await UserClient("access-other@test.com");
        using var _ = client;

        // Act
        var response = await client.PostAsJsonAsync($"/api/collections/{collection.Id}/access", new { collectionId = collection.Id });

        // Assert
        response.StatusCode.ShouldBe(HttpStatusCode.NotFound);
    }

    [Fact(DisplayName = "When an admin who is not the owner opens a private collection, POST /api/collections/{id}/access returns NotFound.")]
    public async Task Access_PrivateAdmin_ReturnsNotFound()
    {
        // Arrange
        await ResetStateAsync();
        var owner = await CreateTestUser("access-admin-owner@test.com", Password);
        var collection = await SeedCollectionAsync(owner.Id, "Private Set", CollectionVisibility.Private);
        var (client, _) = await AdminClient("access-admin@test.com");
        using var _ = client;

        // Act
        var response = await client.PostAsJsonAsync($"/api/collections/{collection.Id}/access", new { collectionId = collection.Id });

        // Assert
        response.StatusCode.ShouldBe(HttpStatusCode.NotFound);
    }

    [Fact(DisplayName = "When the collection id is unknown, POST /api/collections/{id}/access returns NotFound.")]
    public async Task Access_UnknownId_ReturnsNotFound()
    {
        // Arrange
        await ResetStateAsync();
        using var client = Factory.CreateClient();
        var id = Guid.NewGuid();

        // Act
        var response = await client.PostAsJsonAsync($"/api/collections/{id}/access", new { collectionId = id });

        // Assert
        response.StatusCode.ShouldBe(HttpStatusCode.NotFound);
    }

    [Fact(DisplayName = "When the route id and the body id differ, POST /api/collections/{id}/access returns BadRequest.")]
    public async Task Access_IdMismatch_ReturnsBadRequest()
    {
        // Arrange
        await ResetStateAsync();
        using var client = Factory.CreateClient();

        // Act
        var response = await client.PostAsJsonAsync($"/api/collections/{Guid.NewGuid()}/access", new { collectionId = Guid.NewGuid() });

        // Assert
        response.StatusCode.ShouldBe(HttpStatusCode.BadRequest);
    }
}
