using System.Net;
using System.Text.Json;
using Shouldly;
using Xunit;

namespace PolyBucket.Api.Tests.Features.Collections.GetFavoriteCollections;

[Collection("TestCollection")]
public class GetFavoriteCollectionsIntegrationTests : CollectionsIntegrationTest
{
    public GetFavoriteCollectionsIntegrationTests(TestCollectionFixture testFixture) : base(testFixture)
    {
    }

    [Fact(DisplayName = "When another user has a favorite, GET /api/collections/favorites omits that row.")]
    public async Task Favorites_OtherUser_IsAbsent()
    {
        // Arrange
        await ResetStateAsync();
        var (client, user) = await UserClient("fav-list@test.com");
        using var _ = client;
        var other = await CreateTestUser("fav-list-other@test.com", Password);
        await SeedCollectionAsync(user.Id, "Mine", favorite: true);
        await SeedCollectionAsync(other.Id, "Theirs", favorite: true);

        // Act
        var names = await Names(client);

        // Assert
        names.ShouldBe(["Mine"]);
    }

    [Fact(DisplayName = "When a collection is not a favorite, GET /api/collections/favorites omits that row.")]
    public async Task Favorites_NotFavorite_IsAbsent()
    {
        // Arrange
        await ResetStateAsync();
        var (client, user) = await UserClient("fav-skip@test.com");
        using var _ = client;
        await SeedCollectionAsync(user.Id, "Mine", favorite: true);
        await SeedCollectionAsync(user.Id, "Nope", favorite: false);

        // Act
        var names = await Names(client);

        // Assert
        names.ShouldBe(["Mine"]);
    }

    [Fact(DisplayName = "When a favorite is soft-deleted, GET /api/collections/favorites still returns it and omits the password hash.")]
    public async Task Favorites_Deleted_IsPresentWithoutHash()
    {
        // Arrange
        await ResetStateAsync();
        var (client, user) = await UserClient("fav-deleted@test.com");
        using var _ = client;
        await SeedCollectionAsync(
            user.Id,
            "Gone But Listed",
            favorite: true,
            passwordHash: "stored-hash-value",
            deletedAt: DateTime.UtcNow);

        // Act
        var response = await client.GetAsync("/api/collections/favorites");

        // Assert
        response.StatusCode.ShouldBe(HttpStatusCode.OK);
        var raw = await response.Content.ReadAsStringAsync();
        raw.ShouldNotContain("passwordHash");
        raw.ShouldNotContain("stored-hash-value");
        NamesFrom(raw).ShouldBe(["Gone But Listed"]);
    }

    private static async Task<List<string>> Names(HttpClient client)
    {
        var response = await client.GetAsync("/api/collections/favorites");
        response.StatusCode.ShouldBe(HttpStatusCode.OK);
        return NamesFrom(await response.Content.ReadAsStringAsync());
    }

    private static List<string> NamesFrom(string raw)
    {
        using var doc = JsonDocument.Parse(raw);
        return doc.RootElement.GetProperty("collections").EnumerateArray()
            .Select(item => item.GetProperty("name").GetString()!)
            .ToList();
    }
}
