using System.Net;
using Shouldly;

namespace PolyBucket.Api.Tests.Features.Comments.DeleteComment;

[Collection("TestCollection")]
public class DeleteCommentIntegrationTests : CommentsIntegrationTest
{
    public DeleteCommentIntegrationTests(TestCollectionFixture testFixture) : base(testFixture)
    {
    }

    [Fact(DisplayName = "When the request is unauthenticated, DeleteComment returns Unauthorized.")]
    public async Task DeleteComment_WithoutAuthentication_ReturnsUnauthorized()
    {
        // Arrange
        await ResetStateAsync();
        var client = Factory.CreateClient();

        // Act
        var response = await client.DeleteAsync($"/api/comments/{Guid.NewGuid()}");

        // Assert
        response.StatusCode.ShouldBe(HttpStatusCode.Unauthorized);
    }

    [Fact(DisplayName = "When the author deletes a comment, the comment is removed.")]
    public async Task DeleteComment_Author_ReturnsNoContent()
    {
        // Arrange
        await ResetStateAsync();
        var seeded = await SeedCommentAsync("delete-author@test.com");
        using var client = await AuthorizedClient(seeded.Author.Email);

        // Act
        var response = await client.DeleteAsync($"/api/comments/{seeded.Comment.Id}");

        // Assert
        response.StatusCode.ShouldBe(HttpStatusCode.NoContent);
        (await FindCommentAsync(seeded.Comment.Id)).ShouldBeNull();
    }

    [Fact(DisplayName = "When another user deletes a comment, the comment stays and the response is NotFound.")]
    public async Task DeleteComment_OtherUser_ReturnsNotFound()
    {
        // Arrange
        await ResetStateAsync();
        var seeded = await SeedCommentAsync("delete-owner@test.com");
        using var client = await ClientFor("delete-other@test.com", "User");

        // Act
        var response = await client.DeleteAsync($"/api/comments/{seeded.Comment.Id}");

        // Assert
        response.StatusCode.ShouldBe(HttpStatusCode.NotFound);
        (await FindCommentAsync(seeded.Comment.Id)).ShouldNotBeNull();
    }

    [Fact(DisplayName = "When an admin deletes another user's comment, the comment is removed.")]
    public async Task DeleteComment_Admin_ReturnsNoContent()
    {
        // Arrange
        await ResetStateAsync();
        var seeded = await SeedCommentAsync("delete-admin-owner@test.com");
        using var client = await ClientFor("delete-admin@test.com", "Admin");

        // Act
        var response = await client.DeleteAsync($"/api/comments/{seeded.Comment.Id}");

        // Assert
        response.StatusCode.ShouldBe(HttpStatusCode.NoContent);
        (await FindCommentAsync(seeded.Comment.Id)).ShouldBeNull();
    }

    [Fact(DisplayName = "When a moderator deletes another user's comment, the response is NotFound.")]
    public async Task DeleteComment_Moderator_ReturnsNotFound()
    {
        // Arrange
        await ResetStateAsync();
        var seeded = await SeedCommentAsync("delete-mod-owner@test.com");
        using var client = await ClientFor("delete-mod@test.com", "Moderator");

        // Act
        var response = await client.DeleteAsync($"/api/comments/{seeded.Comment.Id}");

        // Assert
        response.StatusCode.ShouldBe(HttpStatusCode.NotFound);
        (await FindCommentAsync(seeded.Comment.Id)).ShouldNotBeNull();
    }

    [Fact(DisplayName = "When the comment does not exist, DeleteComment returns NotFound.")]
    public async Task DeleteComment_Unknown_ReturnsNotFound()
    {
        // Arrange
        await ResetStateAsync();
        using var client = await ClientFor("delete-missing@test.com", "User");

        // Act
        var response = await client.DeleteAsync($"/api/comments/{Guid.NewGuid()}");

        // Assert
        response.StatusCode.ShouldBe(HttpStatusCode.NotFound);
    }
}
