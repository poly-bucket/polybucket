using System;
using System.Collections.Generic;
using System.Linq;
using PolyBucket.Database.Entities.Collections;
using PolyBucket.Database.Entities.Models;
using PolyBucket.Api.Features.Search.Domain;
using PolyBucket.Api.Features.Search.Repository;
using Shouldly;
using Xunit;

namespace PolyBucket.Api.Tests.Features.Search;

public class SearchQueryBuilderTests
{
    private static readonly User Author = new() { Id = Guid.NewGuid(), Username = "maker", Email = "maker@example.com" };

    private static Model CreateModel(
        string name,
        string? description = null,
        DateTime? createdAt = null,
        int downloads = 0,
        int likes = 0,
        int dislikes = 0) => new()
    {
        Id = Guid.NewGuid(),
        Name = name,
        Description = description ?? string.Empty,
        Author = Author,
        AuthorId = Author.Id,
        CreatedAt = createdAt ?? DateTime.UtcNow,
        Downloads = downloads,
        Likes = likes,
        Dislikes = dislikes
    };

    private static List<string> RankNames(IEnumerable<Model> models, string term, string? sortBy = null, bool descending = false)
    {
        var scored = SearchQueryBuilder.ScoreModels(models.AsQueryable(), SearchQueryBuilder.NormalizeTerm(term), SearchTextMode.Basic);
        return SearchQueryBuilder.OrderModels(scored, sortBy, descending).Select(s => s.Entity.Name).ToList();
    }

    [Fact(DisplayName = "When ranking by relevance, exact name matches come before prefix, then substring, then description-only matches.")]
    public void OrderModels_Relevance_RanksExactThenPrefixThenContainsThenDescription()
    {
        // Arrange
        var models = new[]
        {
            CreateModel("Printable gear", description: "benchy compatible"),
            CreateModel("Classic benchy"),
            CreateModel("Benchy remix"),
            CreateModel("Benchy")
        };

        // Act
        var ranked = RankNames(models, "  BENCHY ");

        // Assert
        ranked.ShouldBe(new[] { "Benchy", "Benchy remix", "Classic benchy", "Printable gear" });
    }

    [Fact(DisplayName = "When scores tie, newer items come first and ids break any remaining ties so pages never overlap.")]
    public void OrderModels_Ties_AreBrokenByCreatedAtThenId()
    {
        // Arrange
        var now = DateTime.UtcNow;
        var models = new[]
        {
            CreateModel("Benchy older", createdAt: now.AddDays(-2)),
            CreateModel("Benchy newer", createdAt: now)
        };

        // Act
        var ranked = RankNames(models, "benchy");

        // Assert
        ranked.ShouldBe(new[] { "Benchy newer", "Benchy older" });
    }

    [Fact(DisplayName = "When sorting by downloads descending, relevance is ignored.")]
    public void OrderModels_ByDownloads_IgnoresRelevance()
    {
        // Arrange
        var models = new[]
        {
            CreateModel("Benchy", downloads: 1),
            CreateModel("Benchy remix", downloads: 50)
        };

        // Act
        var ranked = RankNames(models, "benchy", "downloads", descending: true);

        // Assert
        ranked.ShouldBe(new[] { "Benchy remix", "Benchy" });
    }

    [Fact(DisplayName = "When nothing in the name, description, tags, categories, or author matches, the model is filtered out.")]
    public void ScoreModels_NoMatch_IsFiltered()
    {
        // Arrange
        var models = new[] { CreateModel("Calibration cube") };

        // Act
        var ranked = RankNames(models, "benchy");

        // Assert
        ranked.ShouldBeEmpty();
    }

    [Theory(DisplayName = "When building LIKE patterns, wildcard characters in user input are escaped.")]
    [InlineData("100%", "%100\\%%")]
    [InlineData("a_b", "%a\\_b%")]
    [InlineData("c:\\x", "%c:\\\\x%")]
    public void ContainsPattern_EscapesWildcards(string term, string expected)
    {
        // Arrange
        var input = term;

        // Act
        var pattern = SearchQueryBuilder.ContainsPattern(input);

        // Assert
        pattern.ShouldBe(expected);
    }

    [Fact(DisplayName = "When a tag, category, description, or author name matches, the model stays in the result.")]
    public void ScoreModels_FieldMatches_IncludeTagCategoryDescriptionAndAuthor()
    {
        // Arrange
        var byTag = CreateModel("Cube");
        byTag.Tags.Add(new Tag { Id = Guid.NewGuid(), Name = "lathe" });
        var byCategory = CreateModel("Sphere");
        byCategory.Categories.Add(new Category { Id = Guid.NewGuid(), Name = "lathe tools" });
        var byDescription = CreateModel("Plain", description: "A lathe bed");
        var byAuthor = CreateModel("Hook");
        var author = new User { Id = Guid.NewGuid(), Username = "lathefan", Email = "lathefan@example.com" };
        byAuthor.Author = author;
        byAuthor.AuthorId = author.Id;
        var none = CreateModel("Bowl");

        // Act
        var ranked = RankNames(new[] { byTag, byCategory, byDescription, byAuthor, none }, "lathe");

        // Assert
        ranked.ShouldBe(new[] { "Cube", "Sphere", "Plain", "Hook" }, ignoreOrder: true);
    }

    [Fact(DisplayName = "When created times tie, model ids break the relevance order.")]
    public void OrderModels_SameScoreAndTime_OrdersById()
    {
        // Arrange
        var now = new DateTime(2026, 1, 2, 0, 0, 0, DateTimeKind.Utc);
        var low = CreateModel("Benchy low", createdAt: now);
        low.Id = Guid.Parse("00000000-0000-0000-0000-000000000001");
        var high = CreateModel("Benchy high", createdAt: now);
        high.Id = Guid.Parse("00000000-0000-0000-0000-000000000002");

        // Act
        var ranked = RankNames(new[] { high, low }, "benchy");

        // Assert
        ranked.ShouldBe(new[] { "Benchy low", "Benchy high" });
    }

    [Fact(DisplayName = "When a sort key is known, models use that key. An unknown key stays on relevance.")]
    public void OrderModels_SortKeys_ChangeOrder()
    {
        // Arrange
        var now = DateTime.UtcNow;
        var older = CreateModel("Rankme older", createdAt: now.AddDays(-2), downloads: 5, likes: 1, dislikes: 9);
        var newer = CreateModel("Rankme newer", createdAt: now, downloads: 1, likes: 4, dislikes: 0);

        // Act
        var byCreatedAscending = RankNames(new[] { newer, older }, "rankme", "createdat", descending: false);
        var byCreatedDescending = RankNames(new[] { older, newer }, "rankme", " CreatedAt ", descending: true);
        var byDownloadsDescending = RankNames(new[] { newer, older }, "rankme", "downloads", descending: true);
        var byDownloadsAscending = RankNames(new[] { newer, older }, "rankme", "downloads", descending: false);
        var byLikesDescending = RankNames(new[] { older, newer }, "rankme", "likes", descending: true);
        var byDislikesDescending = RankNames(new[] { newer, older }, "rankme", "dislikes", descending: true);
        var byScoreDescending = RankNames(new[] { older, newer }, "rankme", "score", descending: true);
        var byScoreAscending = RankNames(new[] { newer, older }, "rankme", "score", descending: false);
        var byUnknown = RankNames(new[] { older, newer }, "rankme", "nope", descending: true);

        // Assert
        byCreatedAscending.ShouldBe(new[] { "Rankme older", "Rankme newer" });
        byCreatedDescending.ShouldBe(new[] { "Rankme newer", "Rankme older" });
        byDownloadsDescending.ShouldBe(new[] { "Rankme older", "Rankme newer" });
        byDownloadsAscending.ShouldBe(new[] { "Rankme newer", "Rankme older" });
        byLikesDescending.ShouldBe(new[] { "Rankme newer", "Rankme older" });
        byDislikesDescending.ShouldBe(new[] { "Rankme older", "Rankme newer" });
        byScoreDescending.ShouldBe(new[] { "Rankme newer", "Rankme older" });
        byScoreAscending.ShouldBe(new[] { "Rankme older", "Rankme newer" });
        byUnknown.ShouldBe(new[] { "Rankme newer", "Rankme older" });
    }

    [Fact(DisplayName = "When a user name, first name, last name, or bio matches, the user stays in the result. An email does not match.")]
    public void ScoreUsers_MatchesProfileFields_NotEmail()
    {
        // Arrange
        var user = new User
        {
            Id = Guid.NewGuid(),
            Username = "plain",
            Email = "secret-token@example.com",
            FirstName = "Ann",
            LastName = "Lee",
            Bio = "prints gears",
            CreatedAt = DateTime.UtcNow
        };

        // Act
        var byUsername = RankUsers(new[] { user }, "plain");
        var byFirst = RankUsers(new[] { user }, "ann");
        var byLast = RankUsers(new[] { user }, "lee");
        var byBio = RankUsers(new[] { user }, "gears");
        var byEmail = RankUsers(new[] { user }, "secret-token");

        // Assert
        byUsername.ShouldBe(new[] { "plain" });
        byFirst.ShouldBe(new[] { "plain" });
        byLast.ShouldBe(new[] { "plain" });
        byBio.ShouldBe(new[] { "plain" });
        byEmail.ShouldBeEmpty();
    }

    [Fact(DisplayName = "When users share a score, createdat changes order and downloads stays on relevance.")]
    public void OrderUsers_CreatedAtChangesOrder_DownloadsDoesNot()
    {
        // Arrange
        var now = DateTime.UtcNow;
        var users = new[]
        {
            new User { Id = Guid.NewGuid(), Username = "olderuser", Email = "o@e.com", Bio = "rankbio", CreatedAt = now.AddDays(-2) },
            new User { Id = Guid.NewGuid(), Username = "neweruser", Email = "n@e.com", Bio = "rankbio", CreatedAt = now }
        };

        // Act
        var byCreated = RankUsers(users, "rankbio", "createdat", descending: false);
        var byDownloads = RankUsers(users, "rankbio", "downloads", descending: true);

        // Assert
        byCreated.ShouldBe(new[] { "olderuser", "neweruser" });
        byDownloads.ShouldBe(new[] { "neweruser", "olderuser" });
    }

    [Fact(DisplayName = "When a collection name, description, or owner name matches, the collection stays in the result.")]
    public void ScoreCollections_MatchesNameDescriptionAndOwner()
    {
        // Arrange
        var owner = new User { Id = Guid.NewGuid(), Username = "lathefan", Email = "o@e.com" };
        var byName = new Collection { Id = Guid.NewGuid(), Name = "Lathe jigs", Owner = owner, OwnerId = owner.Id, CreatedAt = DateTime.UtcNow };
        var byDescription = new Collection
        {
            Id = Guid.NewGuid(),
            Name = "Shop notes",
            Description = "lathe setup",
            Owner = owner,
            OwnerId = owner.Id,
            CreatedAt = DateTime.UtcNow
        };
        var otherOwner = new User { Id = Guid.NewGuid(), Username = "other", Email = "x@e.com" };
        var byOwner = new Collection
        {
            Id = Guid.NewGuid(),
            Name = "Hooks",
            Owner = new User { Id = Guid.NewGuid(), Username = "lathefan", Email = "l@e.com" },
            CreatedAt = DateTime.UtcNow
        };
        byOwner.OwnerId = byOwner.Owner.Id;
        var none = new Collection { Id = Guid.NewGuid(), Name = "Bowls", Owner = otherOwner, OwnerId = otherOwner.Id, CreatedAt = DateTime.UtcNow };

        // Act
        var ranked = RankCollections(new[] { byName, byDescription, byOwner, none }, "lathe");

        // Assert
        ranked.ShouldBe(new[] { "Lathe jigs", "Shop notes", "Hooks" }, ignoreOrder: true);
    }

    [Fact(DisplayName = "When collections share a score, createdat changes order and downloads stays on relevance.")]
    public void OrderCollections_CreatedAtChangesOrder_DownloadsDoesNot()
    {
        // Arrange
        var now = DateTime.UtcNow;
        var owner = new User { Id = Guid.NewGuid(), Username = "owner", Email = "o@e.com" };
        var collections = new[]
        {
            new Collection { Id = Guid.NewGuid(), Name = "Older bin", Description = "rankbin", Owner = owner, OwnerId = owner.Id, CreatedAt = now.AddDays(-2) },
            new Collection { Id = Guid.NewGuid(), Name = "Newer bin", Description = "rankbin", Owner = owner, OwnerId = owner.Id, CreatedAt = now }
        };

        // Act
        var byCreated = RankCollections(collections, "rankbin", "createdat", descending: false);
        var byDownloads = RankCollections(collections, "rankbin", "downloads", descending: true);

        // Assert
        byCreated.ShouldBe(new[] { "Older bin", "Newer bin" });
        byDownloads.ShouldBe(new[] { "Newer bin", "Older bin" });
    }

    private static List<string> RankUsers(IEnumerable<User> users, string term, string? sortBy = null, bool descending = false)
    {
        var scored = SearchQueryBuilder.ScoreUsers(users.AsQueryable(), SearchQueryBuilder.NormalizeTerm(term), SearchTextMode.Basic);
        return SearchQueryBuilder.OrderUsers(scored, sortBy, descending).Select(s => s.Entity.Username).ToList();
    }

    private static List<string> RankCollections(IEnumerable<Collection> collections, string term, string? sortBy = null, bool descending = false)
    {
        var scored = SearchQueryBuilder.ScoreCollections(collections.AsQueryable(), SearchQueryBuilder.NormalizeTerm(term), SearchTextMode.Basic);
        return SearchQueryBuilder.OrderCollections(scored, sortBy, descending).Select(s => s.Entity.Name).ToList();
    }
}
