using System.Net;
using System.Net.Http.Json;
using Microsoft.EntityFrameworkCore;
using Shouldly;
using Xunit;

namespace PolyBucket.Api.Tests.Features.Collections.FavoriteCollection;

[Collection("TestCollection")]
public class FavoriteCollectionIntegrationTests : CollectionsIntegrationTest
{
    public FavoriteCollectionIntegrationTests(TestCollectionFixture testFixture) : base(testFixture)
    {
    }

    [Fact(DisplayName = "When the caller is anonymous, POST /api/collections/{id}/favorite returns Unauthorized.")]
    public async Task Favorite_Anonymous_ReturnsUnauthorized()
    {
        // Arrange
        await ResetStateAsync();
        using var client = Factory.CreateClient();
        var id = Guid.NewGuid();

        // Act
        var response = await client.PostAsJsonAsync($"/api/collections/{id}/favorite", new { collectionId = id, isFavorite = true });

        // Assert
        response.StatusCode.ShouldBe(HttpStatusCode.Unauthorized);
    }

    [Fact(DisplayName = "When the route id and the body id differ, POST /api/collections/{id}/favorite returns BadRequest.")]
    public async Task Favorite_IdMismatch_ReturnsBadRequest()
    {
        // Arrange
        await ResetStateAsync();
        var (client, _) = await UserClient("fav-mismatch@test.com");
        using var _ = client;

        // Act
        var response = await client.PostAsJsonAsync(
            $"/api/collections/{Guid.NewGuid()}/favorite",
            new { collectionId = Guid.NewGuid(), isFavorite = true });

        // Assert
        response.StatusCode.ShouldBe(HttpStatusCode.BadRequest);
    }

    [Fact(DisplayName = "When the collection id is unknown, POST /api/collections/{id}/favorite returns NotFound.")]
    public async Task Favorite_UnknownId_ReturnsNotFound()
    {
        // Arrange
        await ResetStateAsync();
        var (client, _) = await UserClient("fav-missing@test.com");
        using var _ = client;
        var id = Guid.NewGuid();

        // Act
        var response = await client.PostAsJsonAsync($"/api/collections/{id}/favorite", new { collectionId = id, isFavorite = true });

        // Assert
        response.StatusCode.ShouldBe(HttpStatusCode.NotFound);
    }

    [Fact(DisplayName = "When another user favorites the collection, POST /api/collections/{id}/favorite returns Forbidden.")]
    public async Task Favorite_OtherUser_ReturnsForbidden()
    {
        // Arrange
        await ResetStateAsync();
        var owner = await CreateTestUser("fav-owner@test.com", Password);
        var collection = await SeedCollectionAsync(owner.Id, "Theirs");
        var (client, _) = await UserClient("fav-other@test.com");
        using var _ = client;

        // Act
        var response = await client.PostAsJsonAsync(
            $"/api/collections/{collection.Id}/favorite",
            new { collectionId = collection.Id, isFavorite = true });

        // Assert
        response.StatusCode.ShouldBe(HttpStatusCode.Forbidden);
        DbContext.ChangeTracker.Clear();
        (await DbContext.Collections.AsNoTracking().SingleAsync(item => item.Id == collection.Id)).Favorite.ShouldBeFalse();
    }

    [Fact(DisplayName = "When the owner sets favorite true and then false, the stored flag matches.")]
    public async Task Favorite_Owner_TogglesFlag()
    {
        // Arrange
        await ResetStateAsync();
        var (client, user) = await UserClient("fav-owner-ok@test.com");
        using var _ = client;
        var collection = await SeedCollectionAsync(user.Id, "Mine");

        // Act
        var added = await client.PostAsJsonAsync(
            $"/api/collections/{collection.Id}/favorite",
            new { collectionId = collection.Id, isFavorite = true });
        DbContext.ChangeTracker.Clear();
        var afterAdd = await DbContext.Collections.AsNoTracking().SingleAsync(item => item.Id == collection.Id);
        var removed = await client.PostAsJsonAsync(
            $"/api/collections/{collection.Id}/favorite",
            new { collectionId = collection.Id, isFavorite = false });
        DbContext.ChangeTracker.Clear();
        var afterRemove = await DbContext.Collections.AsNoTracking().SingleAsync(item => item.Id == collection.Id);

        // Assert
        added.StatusCode.ShouldBe(HttpStatusCode.OK);
        afterAdd.Favorite.ShouldBeTrue();
        removed.StatusCode.ShouldBe(HttpStatusCode.OK);
        afterRemove.Favorite.ShouldBeFalse();
    }
}
