using System.Net;
using System.Net.Http.Json;
using PolyBucket.Api.Features.Authentication.Authorization;
using Shouldly;

namespace PolyBucket.Api.Tests.Features.Comments.UpdateComment;

[Collection("TestCollection")]
public class UpdateCommentIntegrationTests : CommentsIntegrationTest
{
    public UpdateCommentIntegrationTests(TestCollectionFixture testFixture) : base(testFixture)
    {
    }

    [Fact(DisplayName = "When the request is unauthenticated, UpdateComment returns Unauthorized.")]
    public async Task UpdateComment_WithoutAuthentication_ReturnsUnauthorized()
    {
        // Arrange
        await ResetStateAsync();
        var client = Factory.CreateClient();

        // Act
        var response = await client.PutAsJsonAsync($"/api/comments/{Guid.NewGuid()}", new { content = "next" });

        // Assert
        response.StatusCode.ShouldBe(HttpStatusCode.Unauthorized);
    }

    [Fact(DisplayName = "When the author updates a comment, the comment is marked edited.")]
    public async Task UpdateComment_Author_MarksEdited()
    {
        // Arrange
        await ResetStateAsync();
        var seeded = await SeedCommentAsync("update-author@test.com");
        using var client = await AuthorizedClient(seeded.Author.Email);

        // Act
        var response = await client.PutAsJsonAsync($"/api/comments/{seeded.Comment.Id}", new { content = "revised" });

        // Assert
        response.StatusCode.ShouldBe(HttpStatusCode.OK);
        var row = (await FindCommentAsync(seeded.Comment.Id))!;
        row.Content.ShouldBe("revised");
        row.IsEdited.ShouldBeTrue();
    }

    [Fact(DisplayName = "When another user updates a comment, UpdateComment returns Forbidden.")]
    public async Task UpdateComment_OtherUser_ReturnsForbidden()
    {
        // Arrange
        await ResetStateAsync();
        var seeded = await SeedCommentAsync("update-owner@test.com");
        using var client = await ClientFor("update-other@test.com", "User");

        // Act
        var response = await client.PutAsJsonAsync($"/api/comments/{seeded.Comment.Id}", new { content = "nope" });

        // Assert
        response.StatusCode.ShouldBe(HttpStatusCode.Forbidden);
    }

    [Fact(DisplayName = "When a moderator has edit-any, UpdateComment updates another user's comment.")]
    public async Task UpdateComment_ModeratorEditAny_UpdatesOtherAuthor()
    {
        // Arrange
        await ResetStateAsync();
        var seeded = await SeedCommentAsync("update-owner-mod@test.com");
        using var client = await ClientFor("update-mod-edit@test.com", "Moderator");

        // Act
        var response = await client.PutAsJsonAsync($"/api/comments/{seeded.Comment.Id}", new { content = "moderator fix" });

        // Assert
        response.StatusCode.ShouldBe(HttpStatusCode.OK);
        (await FindCommentAsync(seeded.Comment.Id))!.Content.ShouldBe("moderator fix");
    }

    [Fact(DisplayName = "When the author updates a moderated comment, UpdateComment returns Forbidden.")]
    public async Task UpdateComment_Moderated_ReturnsForbidden()
    {
        // Arrange
        await ResetStateAsync();
        var seeded = await SeedCommentAsync("update-moderated@test.com", moderated: true);
        using var client = await AuthorizedClient(seeded.Author.Email);

        // Act
        var response = await client.PutAsJsonAsync($"/api/comments/{seeded.Comment.Id}", new { content = "nope" });

        // Assert
        response.StatusCode.ShouldBe(HttpStatusCode.Forbidden);
    }

    [Fact(DisplayName = "When the comment does not exist, UpdateComment returns BadRequest.")]
    public async Task UpdateComment_Unknown_ReturnsBadRequest()
    {
        // Arrange
        await ResetStateAsync();
        using var client = await ClientFor("update-missing@test.com", "User");

        // Act
        var response = await client.PutAsJsonAsync($"/api/comments/{Guid.NewGuid()}", new { content = "hello" });

        // Assert
        response.StatusCode.ShouldBe(HttpStatusCode.BadRequest);
        (await ReadBody(response)).GetProperty("message").GetString().ShouldBe("Comment not found");
    }

    [Fact(DisplayName = "When the content is blank, UpdateComment returns BadRequest.")]
    public async Task UpdateComment_BlankContent_ReturnsBadRequest()
    {
        // Arrange
        await ResetStateAsync();
        var seeded = await SeedCommentAsync("update-blank@test.com");
        using var client = await AuthorizedClient(seeded.Author.Email);

        // Act
        var response = await client.PutAsJsonAsync($"/api/comments/{seeded.Comment.Id}", new { content = "" });

        // Assert
        response.StatusCode.ShouldBe(HttpStatusCode.BadRequest);
    }

    [Fact(DisplayName = "When the content is longer than 2000 characters, UpdateComment returns BadRequest.")]
    public async Task UpdateComment_ContentTooLong_ReturnsBadRequest()
    {
        // Arrange
        await ResetStateAsync();
        var seeded = await SeedCommentAsync("update-long@test.com");
        using var client = await AuthorizedClient(seeded.Author.Email);

        // Act
        var response = await client.PutAsJsonAsync($"/api/comments/{seeded.Comment.Id}", new { content = new string('a', CommentLimits.MaxContentLength + 1) });

        // Assert
        response.StatusCode.ShouldBe(HttpStatusCode.BadRequest);
    }

    [Fact(DisplayName = "When email verification is required and the caller is unverified, UpdateComment returns Forbidden.")]
    public async Task UpdateComment_UnverifiedEmail_ReturnsForbidden()
    {
        // Arrange
        await ResetStateAsync();
        await RequireEmailVerificationAsync();
        var seeded = await SeedCommentAsync("update-unverified@test.com");
        using var client = await UnverifiedClient(seeded.Author);

        // Act
        var response = await client.PutAsJsonAsync($"/api/comments/{seeded.Comment.Id}", new { content = "changed" });

        // Assert
        response.StatusCode.ShouldBe(HttpStatusCode.Forbidden);
        (await response.Content.ReadAsStringAsync()).ShouldContain(RequireVerifiedEmailAttribute.ErrorCode);
    }
}
