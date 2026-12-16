using Microsoft.EntityFrameworkCore;
using PolyBucket.Api.Features.Collections.GetUserCollections.Domain;
using PolyBucket.Api.Features.Collections.GetUserCollections.Repository;
using Shouldly;
using Xunit;

namespace PolyBucket.Api.Tests.Features.Collections.GetUserCollections.Repository;

public class GetUserCollectionsRepositoryTests
{
    [Fact(DisplayName = "When the user id is unknown, the repository throws KeyNotFoundException.")]
    public async Task GetUserCollections_UnknownUser_Throws()
    {
        // Arrange
        await using var context = CreateContext();
        var sut = new CollectionRepository(context);

        // Act
        var act = () => sut.GetUserCollectionsAsync(Query(Guid.NewGuid(), Guid.NewGuid(), false));

        // Assert
        await Should.ThrowAsync<KeyNotFoundException>(act);
    }

    [Fact(DisplayName = "When a stranger requests a private profile, the repository throws UnauthorizedAccessException.")]
    public async Task GetUserCollections_PrivateProfile_Throws()
    {
        // Arrange
        await using var context = CreateContext();
        var owner = User("owner", isProfilePublic: false);
        context.Users.Add(owner);
        await context.SaveChangesAsync();
        var sut = new CollectionRepository(context);

        // Act
        var act = () => sut.GetUserCollectionsAsync(Query(owner.Id, Guid.NewGuid(), false));

        // Assert
        await Should.ThrowAsync<UnauthorizedAccessException>(act);
    }

    [Fact(DisplayName = "When the owner or an admin requests collections, private and unlisted rows are included and a soft-deleted row is omitted.")]
    public async Task GetUserCollections_OwnerAndAdmin_SeeHiddenRows()
    {
        // Arrange
        await using var context = CreateContext();
        var owner = User("owner");
        context.Users.Add(owner);
        context.Collections.AddRange(
            Collection(owner.Id, "Public Set", CollectionVisibility.Public),
            Collection(owner.Id, "Private Set", CollectionVisibility.Private),
            Collection(owner.Id, "Unlisted Set", CollectionVisibility.Unlisted),
            Collection(owner.Id, "Deleted Set", CollectionVisibility.Public, deletedAt: DateTime.UtcNow));
        await context.SaveChangesAsync();
        var sut = new CollectionRepository(context);

        // Act
        var asOwner = await sut.GetUserCollectionsAsync(Query(owner.Id, owner.Id, false));
        var asAdmin = await sut.GetUserCollectionsAsync(Query(owner.Id, Guid.NewGuid(), true));

        // Assert
        Names(asOwner).OrderBy(name => name).ShouldBe(["Private Set", "Public Set", "Unlisted Set"]);
        Names(asAdmin).OrderBy(name => name).ShouldBe(["Private Set", "Public Set", "Unlisted Set"]);
    }

    [Fact(DisplayName = "When a stranger requests a public profile, only public collections are returned.")]
    public async Task GetUserCollections_Stranger_SeesPublicOnly()
    {
        // Arrange
        await using var context = CreateContext();
        var owner = User("owner");
        context.Users.Add(owner);
        context.Collections.AddRange(
            Collection(owner.Id, "Public Set", CollectionVisibility.Public, passwordHash: "stored-hash-value"),
            Collection(owner.Id, "Private Set", CollectionVisibility.Private),
            Collection(owner.Id, "Unlisted Set", CollectionVisibility.Unlisted));
        await context.SaveChangesAsync();
        var sut = new CollectionRepository(context);

        // Act
        var result = await sut.GetUserCollectionsAsync(Query(owner.Id, Guid.NewGuid(), false));

        // Assert
        result.Collections.Count.ShouldBe(1);
        result.Collections[0].Name.ShouldBe("Public Set");
        result.Collections[0].IsPasswordProtected.ShouldBeTrue();
        var json = System.Text.Json.JsonSerializer.Serialize(result);
        json.ShouldNotContain("passwordHash");
        json.ShouldNotContain("stored-hash-value");
    }

    [Fact(DisplayName = "When the search text matches a name, only that row is returned, and a blank search returns every visible row.")]
    public async Task GetUserCollections_Search_FiltersOrReturnsAll()
    {
        // Arrange
        await using var context = CreateContext();
        var owner = User("owner");
        context.Users.Add(owner);
        context.Collections.AddRange(
            Collection(owner.Id, "Harbor Tools", CollectionVisibility.Public),
            Collection(owner.Id, "Beta Prints", CollectionVisibility.Public));
        await context.SaveChangesAsync();
        var sut = new CollectionRepository(context);

        // Act
        var matched = await sut.GetUserCollectionsAsync(Query(owner.Id, owner.Id, false, "Harbor"));
        var blank = await sut.GetUserCollectionsAsync(Query(owner.Id, owner.Id, false, "   "));

        // Assert
        Names(matched).ShouldBe(["Harbor Tools"]);
        Names(blank).OrderBy(name => name).ShouldBe(["Beta Prints", "Harbor Tools"]);
    }

    [Fact(DisplayName = "When a page is past the end, the list is empty and the total count stays.")]
    public async Task GetUserCollections_PagePastEnd_IsEmpty()
    {
        // Arrange
        await using var context = CreateContext();
        var owner = User("owner");
        context.Users.Add(owner);
        context.Collections.Add(Collection(owner.Id, "Only", CollectionVisibility.Public));
        await context.SaveChangesAsync();
        var sut = new CollectionRepository(context);

        // Act
        var result = await sut.GetUserCollectionsAsync(Query(owner.Id, owner.Id, false, page: 2));

        // Assert
        result.Collections.ShouldBeEmpty();
        result.TotalCount.ShouldBe(1);
    }

    [Fact(DisplayName = "When a linked model is soft-deleted, the model count skips that model.")]
    public async Task GetUserCollections_ModelCount_SkipsDeletedModels()
    {
        // Arrange
        await using var context = CreateContext();
        var owner = User("owner");
        var collection = Collection(owner.Id, "Counted", CollectionVisibility.Public);
        var live = Model(owner.Id, "Live");
        var deleted = Model(owner.Id, "Dead", DateTime.UtcNow);
        context.Users.Add(owner);
        context.Collections.Add(collection);
        context.Models.AddRange(live, deleted);
        await context.SaveChangesAsync();
        context.CollectionModels.AddRange(
            new CollectionModel { CollectionId = collection.Id, ModelId = live.Id },
            new CollectionModel { CollectionId = collection.Id, ModelId = deleted.Id });
        await context.SaveChangesAsync();
        var sut = new CollectionRepository(context);

        // Act
        var result = await sut.GetUserCollectionsAsync(Query(owner.Id, owner.Id, false));

        // Assert
        result.Collections.Single().ModelCount.ShouldBe(1);
    }

    private static GetUserCollectionsQuery Query(
        Guid targetUserId,
        Guid? requestingUserId,
        bool isAdmin,
        string? search = null,
        int page = 1) =>
        new()
        {
            TargetUserId = targetUserId,
            RequestingUserId = requestingUserId,
            IsRequestingUserAdmin = isAdmin,
            Page = page,
            PageSize = 12,
            SearchQuery = search
        };

    private static List<string> Names(PolyBucket.Api.Features.Collections.GetUserCollections.Http.GetUserCollectionsResponseDto result) =>
        result.Collections.Select(item => item.Name).ToList();

    private static PolyBucketDbContext CreateContext()
    {
        var options = new DbContextOptionsBuilder<PolyBucketDbContext>()
            .UseInMemoryDatabase(Guid.NewGuid().ToString())
            .Options;
        return new PolyBucketDbContext(options);
    }

    private static User User(string name, bool isProfilePublic = true) =>
        new()
        {
            Id = Guid.NewGuid(),
            Email = $"{name}@test.com",
            Username = name,
            Salt = "salt",
            PasswordHash = "hash",
            IsProfilePublic = isProfilePublic
        };

    private static Collection Collection(
        Guid ownerId,
        string name,
        CollectionVisibility visibility,
        string? passwordHash = null,
        DateTime? deletedAt = null) =>
        new()
        {
            Id = Guid.NewGuid(),
            Name = name,
            Visibility = visibility,
            PasswordHash = passwordHash,
            OwnerId = ownerId,
            DeletedAt = deletedAt
        };

    private static Model Model(Guid authorId, string name, DateTime? deletedAt = null) =>
        new()
        {
            Id = Guid.NewGuid(),
            Name = name,
            Description = name,
            AuthorId = authorId,
            DeletedAt = deletedAt
        };
}
