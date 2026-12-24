using Microsoft.EntityFrameworkCore;
using PolyBucket.Api.Features.Collections.GetFavoriteCollections.Repository;
using Shouldly;
using Xunit;

namespace PolyBucket.Api.Tests.Features.Collections.GetFavoriteCollections.Repository;

public class GetFavoriteCollectionsRepositoryTests
{
    [Fact(DisplayName = "When favorites are listed, only that user's favorite rows are returned in display order then name.")]
    public async Task GetFavorites_FiltersAndOrders()
    {
        // Arrange
        await using var context = CreateContext();
        var ownerId = Guid.NewGuid();
        var otherId = Guid.NewGuid();
        context.Collections.AddRange(
            Collection(ownerId, "Zulu", favorite: true, displayOrder: 1),
            Collection(ownerId, "Alpha", favorite: true, displayOrder: 1),
            Collection(ownerId, "Later", favorite: true, displayOrder: 2),
            Collection(ownerId, "Skipped", favorite: false, displayOrder: 0),
            Collection(otherId, "Theirs", favorite: true, displayOrder: 0));
        await context.SaveChangesAsync();
        var sut = new GetFavoriteCollectionsRepository(context);

        // Act
        var result = (await sut.GetFavoriteCollectionsByUserIdAsync(ownerId)).ToList();

        // Assert
        result.Select(item => item.Name).ShouldBe(["Alpha", "Zulu", "Later"]);
    }

    [Fact(DisplayName = "When a favorite row is soft-deleted, the repository excludes it and active rows omit password hash.")]
    public async Task GetFavorites_DeletedFavorite_IsExcludedAndActiveHasNoHash()
    {
        // Arrange
        await using var context = CreateContext();
        var ownerId = Guid.NewGuid();
        context.Collections.AddRange(
            Collection(
                ownerId,
                "Gone Favorite",
                favorite: true,
                displayOrder: 0,
                passwordHash: "stored-hash-value",
                deletedAt: DateTime.UtcNow),
            Collection(
                ownerId,
                "Active Favorite",
                favorite: true,
                displayOrder: 1,
                passwordHash: "stored-hash-value",
                deletedAt: null));
        await context.SaveChangesAsync();
        var sut = new GetFavoriteCollectionsRepository(context);

        // Act
        var result = (await sut.GetFavoriteCollectionsByUserIdAsync(ownerId)).ToList();

        // Assert
        result.Count.ShouldBe(1);
        result[0].Name.ShouldBe("Active Favorite");
        var json = System.Text.Json.JsonSerializer.Serialize(result);
        json.ShouldNotContain("passwordHash");
        json.ShouldNotContain("stored-hash-value");
    }

    private static PolyBucketDbContext CreateContext()
    {
        var options = new DbContextOptionsBuilder<PolyBucketDbContext>()
            .UseInMemoryDatabase(Guid.NewGuid().ToString())
            .Options;
        return new PolyBucketDbContext(options);
    }

    private static Collection Collection(
        Guid ownerId,
        string name,
        bool favorite,
        int displayOrder,
        string? passwordHash = null,
        DateTime? deletedAt = null) =>
        new()
        {
            Id = Guid.NewGuid(),
            Name = name,
            OwnerId = ownerId,
            Favorite = favorite,
            DisplayOrder = displayOrder,
            PasswordHash = passwordHash,
            Visibility = CollectionVisibility.Private,
            DeletedAt = deletedAt,
            CreatedAt = DateTime.UtcNow
        };
}
