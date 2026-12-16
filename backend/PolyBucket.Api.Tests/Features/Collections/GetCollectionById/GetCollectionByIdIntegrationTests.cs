using System.Net;
using Shouldly;
using Xunit;

namespace PolyBucket.Api.Tests.Features.Collections.GetCollectionById;

[Collection("TestCollection")]
public class GetCollectionByIdIntegrationTests : CollectionsIntegrationTest
{
    public GetCollectionByIdIntegrationTests(TestCollectionFixture testFixture) : base(testFixture)
    {
    }

    [Fact(DisplayName = "When the id is not a guid, GET /api/collections/{id} returns BadRequest.")]
    public async Task GetById_NonGuid_ReturnsBadRequest()
    {
        // Arrange
        await ResetStateAsync();
        using var client = Factory.CreateClient();

        // Act
        var response = await client.GetAsync("/api/collections/not-a-guid");

        // Assert
        response.StatusCode.ShouldBe(HttpStatusCode.BadRequest);
    }

    [Fact(DisplayName = "When the collection id is unknown, GET /api/collections/{id} returns NotFound.")]
    public async Task GetById_UnknownId_ReturnsNotFound()
    {
        // Arrange
        await ResetStateAsync();
        using var client = Factory.CreateClient();

        // Act
        var response = await client.GetAsync($"/api/collections/{Guid.NewGuid()}");

        // Assert
        response.StatusCode.ShouldBe(HttpStatusCode.NotFound);
    }

    [Fact(DisplayName = "When another user requests a private collection, GET /api/collections/{id} returns NotFound.")]
    public async Task GetById_PrivateOtherUser_ReturnsNotFound()
    {
        // Arrange
        await ResetStateAsync();
        var owner = await CreateTestUser("get-owner@test.com", Password);
        var collection = await SeedCollectionAsync(owner.Id, "Private Set", CollectionVisibility.Private);
        var (client, _) = await UserClient("get-other@test.com");
        using var _ = client;

        // Act
        var response = await client.GetAsync($"/api/collections/{collection.Id}");

        // Assert
        response.StatusCode.ShouldBe(HttpStatusCode.NotFound);
    }

    [Fact(DisplayName = "When an admin who is not the owner requests a private collection, GET /api/collections/{id} returns NotFound.")]
    public async Task GetById_PrivateAdmin_ReturnsNotFound()
    {
        // Arrange
        await ResetStateAsync();
        var owner = await CreateTestUser("get-admin-owner@test.com", Password);
        var collection = await SeedCollectionAsync(owner.Id, "Private Set", CollectionVisibility.Private);
        var (client, _) = await AdminClient("get-admin@test.com");
        using var _ = client;

        // Act
        var response = await client.GetAsync($"/api/collections/{collection.Id}");

        // Assert
        response.StatusCode.ShouldBe(HttpStatusCode.NotFound);
    }

    [Fact(DisplayName = "When a non-owner requests a password-protected unlisted collection, GET /api/collections/{id} returns Unauthorized.")]
    public async Task GetById_UnlistedNonOwner_ReturnsUnauthorized()
    {
        // Arrange
        await ResetStateAsync();
        var owner = await CreateTestUser("get-locked-owner@test.com", Password);
        var collection = await SeedCollectionAsync(owner.Id, "Locked", CollectionVisibility.Unlisted, "stored-hash-value");
        var (client, _) = await UserClient("get-locked-other@test.com");
        using var _ = client;

        // Act
        var response = await client.GetAsync($"/api/collections/{collection.Id}");

        // Assert
        response.StatusCode.ShouldBe(HttpStatusCode.Unauthorized);
    }

    [Fact(DisplayName = "When the owner requests a password-protected unlisted collection, GET /api/collections/{id} returns Ok and omits the hash.")]
    public async Task GetById_Owner_ReturnsOkWithoutHash()
    {
        // Arrange
        await ResetStateAsync();
        var (client, user) = await UserClient("get-owner-ok@test.com");
        using var _ = client;
        var collection = await SeedCollectionAsync(user.Id, "Locked", CollectionVisibility.Unlisted, "stored-hash-value");

        // Act
        var response = await client.GetAsync($"/api/collections/{collection.Id}");

        // Assert
        response.StatusCode.ShouldBe(HttpStatusCode.OK);
        var body = await response.Content.ReadAsStringAsync();
        body.ShouldNotContain("passwordHash");
        body.ShouldNotContain("stored-hash-value");
        body.ShouldContain("Locked");
    }
}
