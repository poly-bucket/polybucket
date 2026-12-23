using System.Net;
using System.Net.Http.Json;
using PolyBucket.Api.Features.ACL.Domain;
using Shouldly;

namespace PolyBucket.Api.Tests.Features.Comments;

[Collection("TestCollection")]
public class CommentAclPermissionIntegrationTests : CommentsIntegrationTest
{
    public CommentAclPermissionIntegrationTests(TestCollectionFixture testFixture) : base(testFixture)
    {
    }

    [Fact(DisplayName = "When a plain user moderates a comment, the response is Forbidden.")]
    public async Task ModerateComment_User_ReturnsForbidden()
    {
        // Arrange
        await ResetStateAsync();
        var seeded = await SeedCommentAsync("acl-moderate-user-owner@test.com");
        using var client = await ClientFor("acl-moderate-user@test.com", "User");

        // Act
        var response = await client.PostAsJsonAsync($"/api/comments/{seeded.Comment.Id}/moderate", new { reason = "spam" });

        // Assert
        response.StatusCode.ShouldBe(HttpStatusCode.Forbidden);
    }

    [Fact(DisplayName = "When a custom role grants comment moderation permission, moderation succeeds.")]
    public async Task ModerateComment_CustomRoleModerator_HidesComment()
    {
        // Arrange
        await ResetStateAsync();
        var seeded = await SeedCommentAsync("acl-moderate-custom-owner@test.com");
        var moderator = await CreateUserWithPermissionsAsync("acl-moderate-custom@test.com", PermissionConstants.MODERATION_MODERATE_COMMENTS);
        using var reader = await AuthorizedClient(seeded.Author.Email);
        using var client = await ClientForUser(moderator);

        // Act
        var response = await client.PostAsJsonAsync($"/api/comments/{seeded.Comment.Id}/moderate", new { reason = "spam" });
        var read = await reader.GetAsync($"/api/comments/{seeded.Comment.Id}");

        // Assert
        response.StatusCode.ShouldBe(HttpStatusCode.OK);
        (await FindCommentAsync(seeded.Comment.Id))!.IsHidden.ShouldBeTrue();
        read.StatusCode.ShouldBe(HttpStatusCode.NotFound);
    }

    [Fact(DisplayName = "When a custom role grants comment moderation permission, hidden comments can be listed.")]
    public async Task GetCommentsForTarget_CustomModerator_IncludesHidden()
    {
        // Arrange
        await ResetStateAsync();
        var seeded = await SeedCommentAsync("acl-hidden-custom-owner@test.com");
        var hidden = await AddCommentAsync(seeded.Author, seeded.Model.Id, "hidden", hidden: true);
        var moderator = await CreateUserWithPermissionsAsync("acl-hidden-custom@test.com", PermissionConstants.MODERATION_MODERATE_COMMENTS);
        using var client = await ClientForUser(moderator);

        // Act
        var response = await client.GetAsync($"/api/comments/target/model/{seeded.Model.Id}?includeHidden=true");

        // Assert
        response.StatusCode.ShouldBe(HttpStatusCode.OK);
        var ids = (await ReadBody(response)).GetProperty("comments").EnumerateArray().Select(item => item.GetProperty("id").GetGuid()).ToList();
        ids.ShouldContain(seeded.Comment.Id);
        ids.ShouldContain(hidden.Id);
    }

    [Fact(DisplayName = "When a custom role grants edit-any permission, another user's comment can be updated.")]
    public async Task UpdateComment_CustomEditAny_UpdatesOtherUsersComment()
    {
        // Arrange
        await ResetStateAsync();
        var seeded = await SeedCommentAsync("acl-edit-owner@test.com");
        var editor = await CreateUserWithPermissionsAsync("acl-edit-any@test.com", PermissionConstants.COMMENT_EDIT_ANY);
        using var client = await ClientForUser(editor);

        // Act
        var response = await client.PutAsJsonAsync($"/api/comments/{seeded.Comment.Id}", new { content = "staff revision" });

        // Assert
        response.StatusCode.ShouldBe(HttpStatusCode.OK);
        (await FindCommentAsync(seeded.Comment.Id))!.Content.ShouldBe("staff revision");
    }

    [Fact(DisplayName = "When a plain user edits another user's comment, UpdateComment returns Forbidden.")]
    public async Task UpdateComment_UserOtherAuthor_ReturnsForbidden()
    {
        // Arrange
        await ResetStateAsync();
        var seeded = await SeedCommentAsync("acl-edit-user-owner@test.com");
        using var client = await ClientFor("acl-edit-user@test.com", "User");

        // Act
        var response = await client.PutAsJsonAsync($"/api/comments/{seeded.Comment.Id}", new { content = "nope" });

        // Assert
        response.StatusCode.ShouldBe(HttpStatusCode.Forbidden);
    }

    [Fact(DisplayName = "When edit-any is granted, a moderated comment still cannot be updated.")]
    public async Task UpdateComment_EditAnyOnModerated_ReturnsForbidden()
    {
        // Arrange
        await ResetStateAsync();
        var seeded = await SeedCommentAsync("acl-edit-mod-owner@test.com", moderated: true);
        var editor = await CreateUserWithPermissionsAsync("acl-edit-mod@test.com", PermissionConstants.COMMENT_EDIT_ANY);
        using var client = await ClientForUser(editor);

        // Act
        var response = await client.PutAsJsonAsync($"/api/comments/{seeded.Comment.Id}", new { content = "nope" });

        // Assert
        response.StatusCode.ShouldBe(HttpStatusCode.Forbidden);
    }
}