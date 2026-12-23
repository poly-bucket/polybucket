using System.Net;
using System.Net.Http.Json;
using PolyBucket.Database.Entities.Collections;
using PolyBucket.Database.Entities.Collections.Enums;
using PolyBucket.Database.Entities.Comments;
using PolyBucket.Database.Entities.Models.Enums;
using Shouldly;

namespace PolyBucket.Api.Tests.Features.Comments;

[Collection("TestCollection")]
public class CommentTargetPrivacyIntegrationTests : CommentsIntegrationTest
{
    public CommentTargetPrivacyIntegrationTests(TestCollectionFixture testFixture) : base(testFixture)
    {
    }

    [Fact(DisplayName = "When a private model has comments, a stranger cannot list them.")]
    public async Task PrivateModel_Stranger_List_ReturnsNotFound()
    {
        // Arrange
        await ResetStateAsync();
        var owner = await CreateTestUser("privacy-owner-list@test.com", Password);
        var model = await ModelFactory.CreateTestModel("Private", "desc", owner.Id);
        model.Privacy = PrivacySettings.Private;
        model.IsPublic = false;
        await DbContext.SaveChangesAsync();
        await AddCommentAsync(owner, model.Id, "secret");
        using var client = await ClientFor("privacy-stranger-list@test.com", "User");

        // Act
        var response = await client.GetAsync($"/api/comments/target/model/{model.Id}");

        // Assert
        response.StatusCode.ShouldBe(HttpStatusCode.NotFound);
    }

    [Fact(DisplayName = "When a private model exists, a stranger cannot create a comment.")]
    public async Task PrivateModel_Stranger_Create_ReturnsNotFound()
    {
        // Arrange
        await ResetStateAsync();
        var owner = await CreateTestUser("privacy-owner-create@test.com", Password);
        var model = await ModelFactory.CreateTestModel("Private create", "desc", owner.Id);
        model.Privacy = PrivacySettings.Private;
        model.IsPublic = false;
        await DbContext.SaveChangesAsync();
        using var stranger = await ClientFor("privacy-stranger-create@test.com", "User");

        // Act
        var response = await stranger.PostAsJsonAsync("/api/comments", CommentBody(model.Id, "intruder"));

        // Assert
        response.StatusCode.ShouldBe(HttpStatusCode.NotFound);
    }

    [Fact(DisplayName = "When a private model has comments, the owner can list them.")]
    public async Task PrivateModel_Owner_List_ReturnsOk()
    {
        // Arrange
        await ResetStateAsync();
        var owner = await CreateTestUser("privacy-owner-ok@test.com", Password);
        var model = await ModelFactory.CreateTestModel("Owner private", "desc", owner.Id);
        model.Privacy = PrivacySettings.Private;
        model.IsPublic = false;
        await DbContext.SaveChangesAsync();
        await AddCommentAsync(owner, model.Id, "mine");
        using var client = await AuthorizedClient(owner.Email);

        // Act
        var response = await client.GetAsync($"/api/comments/target/model/{model.Id}");

        // Assert
        response.StatusCode.ShouldBe(HttpStatusCode.OK);
    }

    [Fact(DisplayName = "When a private model has comments, an admin can list them.")]
    public async Task PrivateModel_Admin_List_ReturnsOk()
    {
        // Arrange
        await ResetStateAsync();
        var owner = await CreateTestUser("privacy-admin-owner@test.com", Password);
        var model = await ModelFactory.CreateTestModel("Admin view", "desc", owner.Id);
        model.Privacy = PrivacySettings.Private;
        model.IsPublic = false;
        await DbContext.SaveChangesAsync();
        await AddCommentAsync(owner, model.Id, "hidden");
        using var client = await ClientFor("privacy-admin@test.com", "Admin");

        // Act
        var response = await client.GetAsync($"/api/comments/target/model/{model.Id}");

        // Assert
        response.StatusCode.ShouldBe(HttpStatusCode.OK);
    }

    [Fact(DisplayName = "When an unlisted model has comments, a signed-in stranger can list them.")]
    public async Task UnlistedModel_Stranger_List_ReturnsOk()
    {
        // Arrange
        await ResetStateAsync();
        var owner = await CreateTestUser("privacy-unlisted-owner@test.com", Password);
        var model = await ModelFactory.CreateTestModel("Unlisted", "desc", owner.Id);
        model.Privacy = PrivacySettings.Unlisted;
        model.IsPublic = false;
        await DbContext.SaveChangesAsync();
        await AddCommentAsync(owner, model.Id, "link only");
        using var client = await ClientFor("privacy-unlisted-stranger@test.com", "User");

        // Act
        var response = await client.GetAsync($"/api/comments/target/model/{model.Id}");

        // Assert
        response.StatusCode.ShouldBe(HttpStatusCode.OK);
    }

    [Fact(DisplayName = "When a private model has a comment, a stranger cannot fetch it by id.")]
    public async Task PrivateModel_Stranger_GetById_ReturnsNotFound()
    {
        // Arrange
        await ResetStateAsync();
        var owner = await CreateTestUser("privacy-getbyid-owner@test.com", Password);
        var model = await ModelFactory.CreateTestModel("Get by id", "desc", owner.Id);
        model.Privacy = PrivacySettings.Private;
        model.IsPublic = false;
        await DbContext.SaveChangesAsync();
        var comment = await AddCommentAsync(owner, model.Id, "private comment");
        using var client = await ClientFor("privacy-getbyid-stranger@test.com", "User");

        // Act
        var response = await client.GetAsync($"/api/comments/{comment.Id}");

        // Assert
        response.StatusCode.ShouldBe(HttpStatusCode.NotFound);
    }

    [Fact(DisplayName = "When a private model has a comment, a stranger cannot read statistics.")]
    public async Task PrivateModel_Stranger_Statistics_ReturnsNotFound()
    {
        // Arrange
        await ResetStateAsync();
        var owner = await CreateTestUser("privacy-stats-owner@test.com", Password);
        var model = await ModelFactory.CreateTestModel("Stats", "desc", owner.Id);
        model.Privacy = PrivacySettings.Private;
        model.IsPublic = false;
        await DbContext.SaveChangesAsync();
        await AddCommentAsync(owner, model.Id, "stats");
        using var client = await ClientFor("privacy-stats-stranger@test.com", "User");

        // Act
        var response = await client.GetAsync($"/api/comments/statistics/model/{model.Id}");

        // Assert
        response.StatusCode.ShouldBe(HttpStatusCode.NotFound);
    }

    [Fact(DisplayName = "When a private model has a comment, a stranger cannot like it.")]
    public async Task PrivateModel_Stranger_Like_ReturnsNotFound()
    {
        // Arrange
        await ResetStateAsync();
        var owner = await CreateTestUser("privacy-like-owner@test.com", Password);
        var stranger = await CreateTestUser("privacy-like-stranger@test.com", Password);
        var model = await ModelFactory.CreateTestModel("Like", "desc", owner.Id);
        model.Privacy = PrivacySettings.Private;
        model.IsPublic = false;
        await DbContext.SaveChangesAsync();
        var comment = await AddCommentAsync(owner, model.Id, "like me");
        using var client = await AuthorizedClient(stranger.Email);

        // Act
        var response = await client.PostAsync($"/api/comments/{comment.Id}/like", null);

        // Assert
        response.StatusCode.ShouldBe(HttpStatusCode.NotFound);
    }

    [Fact(DisplayName = "When a private collection has comments, a non-owner cannot list them.")]
    public async Task PrivateCollection_Stranger_List_ReturnsNotFound()
    {
        // Arrange
        await ResetStateAsync();
        var owner = await CreateTestUser("privacy-col-owner@test.com", Password);
        var collection = new Collection
        {
            Id = Guid.NewGuid(),
            Name = "Private col",
            OwnerId = owner.Id,
            Visibility = CollectionVisibility.Private,
            CreatedAt = DateTime.UtcNow,
            UpdatedAt = DateTime.UtcNow,
            CreatedById = owner.Id,
            UpdatedById = owner.Id
        };
        DbContext.Collections.Add(collection);
        await DbContext.SaveChangesAsync();
        await AddCommentAsync(owner, collection.Id, "col comment", targetType: CommentTargetType.Collection);
        using var client = await ClientFor("privacy-col-stranger@test.com", "User");

        // Act
        var response = await client.GetAsync($"/api/comments/target/collection/{collection.Id}");

        // Assert
        response.StatusCode.ShouldBe(HttpStatusCode.NotFound);
    }

    [Fact(DisplayName = "When a private collection exists, the owner can comment on it.")]
    public async Task PrivateCollection_Owner_Create_ReturnsOk()
    {
        // Arrange
        await ResetStateAsync();
        var owner = await CreateTestUser("privacy-col-owner-create@test.com", Password);
        var collection = new Collection
        {
            Id = Guid.NewGuid(),
            Name = "Owner col",
            OwnerId = owner.Id,
            Visibility = CollectionVisibility.Private,
            CreatedAt = DateTime.UtcNow,
            UpdatedAt = DateTime.UtcNow,
            CreatedById = owner.Id,
            UpdatedById = owner.Id
        };
        DbContext.Collections.Add(collection);
        await DbContext.SaveChangesAsync();
        using var client = await AuthorizedClient(owner.Email);

        // Act
        var response = await client.PostAsJsonAsync("/api/comments", new
        {
            target = new { targetId = collection.Id, targetType = "Collection" },
            content = "owner note"
        });

        // Assert
        response.StatusCode.ShouldBe(HttpStatusCode.OK);
    }

    [Fact(DisplayName = "When a password-protected unlisted collection exists, a stranger cannot list comments.")]
    public async Task PasswordUnlistedCollection_Stranger_List_ReturnsNotFound()
    {
        // Arrange
        await ResetStateAsync();
        var owner = await CreateTestUser("privacy-pwcol-owner@test.com", Password);
        var collection = new Collection
        {
            Id = Guid.NewGuid(),
            Name = "Locked col",
            OwnerId = owner.Id,
            Visibility = CollectionVisibility.Unlisted,
            PasswordHash = "hashed",
            CreatedAt = DateTime.UtcNow,
            UpdatedAt = DateTime.UtcNow,
            CreatedById = owner.Id,
            UpdatedById = owner.Id
        };
        DbContext.Collections.Add(collection);
        await DbContext.SaveChangesAsync();
        await AddCommentAsync(owner, collection.Id, "locked", targetType: CommentTargetType.Collection);
        using var client = await ClientFor("privacy-pwcol-stranger@test.com", "User");

        // Act
        var response = await client.GetAsync($"/api/comments/target/collection/{collection.Id}");

        // Assert
        response.StatusCode.ShouldBe(HttpStatusCode.NotFound);
    }

    [Fact(DisplayName = "When a profile is private, a stranger cannot list comments.")]
    public async Task PrivateProfile_Stranger_List_ReturnsNotFound()
    {
        // Arrange
        await ResetStateAsync();
        var owner = await CreateTestUser("privacy-profile-owner@test.com", Password);
        owner.IsProfilePublic = false;
        await DbContext.SaveChangesAsync();
        await AddCommentAsync(owner, owner.Id, "profile wall", targetType: CommentTargetType.UserProfile);
        using var client = await ClientFor("privacy-profile-stranger@test.com", "User");

        // Act
        var response = await client.GetAsync($"/api/comments/target/userprofile/{owner.Id}");

        // Assert
        response.StatusCode.ShouldBe(HttpStatusCode.NotFound);
    }

    [Fact(DisplayName = "When a profile is private, the owner can list comments.")]
    public async Task PrivateProfile_Owner_List_ReturnsOk()
    {
        // Arrange
        await ResetStateAsync();
        var owner = await CreateTestUser("privacy-profile-owner-ok@test.com", Password);
        owner.IsProfilePublic = false;
        await DbContext.SaveChangesAsync();
        await AddCommentAsync(owner, owner.Id, "my wall", targetType: CommentTargetType.UserProfile);
        using var client = await AuthorizedClient(owner.Email);

        // Act
        var response = await client.GetAsync($"/api/comments/target/userprofile/{owner.Id}");

        // Assert
        response.StatusCode.ShouldBe(HttpStatusCode.OK);
    }

    [Fact(DisplayName = "When a profile is public, a stranger can list comments.")]
    public async Task PublicProfile_Stranger_List_ReturnsOk()
    {
        // Arrange
        await ResetStateAsync();
        var target = await CreateTestUser("privacy-profile-public@test.com", Password);
        target.IsProfilePublic = true;
        await DbContext.SaveChangesAsync();
        await AddCommentAsync(target, target.Id, "hello", targetType: CommentTargetType.UserProfile);
        using var client = await ClientFor("privacy-profile-visitor@test.com", "User");

        // Act
        var response = await client.GetAsync($"/api/comments/target/userprofile/{target.Id}");

        // Assert
        response.StatusCode.ShouldBe(HttpStatusCode.OK);
    }

    [Fact(DisplayName = "When a model id does not exist, listing comments returns NotFound.")]
    public async Task MissingModel_List_ReturnsNotFound()
    {
        // Arrange
        await ResetStateAsync();
        using var client = await ClientFor("privacy-missing@test.com", "User");

        // Act
        var response = await client.GetAsync($"/api/comments/target/model/{Guid.NewGuid()}");

        // Assert
        response.StatusCode.ShouldBe(HttpStatusCode.NotFound);
    }
}