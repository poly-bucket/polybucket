using System.Net;
using Shouldly;

namespace PolyBucket.Api.Tests.Features.Comments.DislikeComment;

[Collection("TestCollection")]
public class DislikeCommentIntegrationTests : CommentsIntegrationTest
{
    public DislikeCommentIntegrationTests(TestCollectionFixture testFixture) : base(testFixture)
    {
    }

    [Fact(DisplayName = "When the request is unauthenticated, DislikeComment returns Unauthorized.")]
    public async Task DislikeComment_WithoutAuthentication_ReturnsUnauthorized()
    {
        // Arrange
        await ResetStateAsync();
        var client = Factory.CreateClient();

        // Act
        var response = await client.PostAsync($"/api/comments/{Guid.NewGuid()}/dislike", null);

        // Assert
        response.StatusCode.ShouldBe(HttpStatusCode.Unauthorized);
    }

    [Fact(DisplayName = "When the comment does not exist, DislikeComment returns NotFound.")]
    public async Task DislikeComment_Unknown_ReturnsNotFound()
    {
        // Arrange
        await ResetStateAsync();
        using var client = await ClientFor("dislike-missing@test.com", "User");

        // Act
        var response = await client.PostAsync($"/api/comments/{Guid.NewGuid()}/dislike", null);

        // Assert
        response.StatusCode.ShouldBe(HttpStatusCode.NotFound);
    }

    [Fact(DisplayName = "When the comment is hidden, DislikeComment returns NotFound.")]
    public async Task DislikeComment_Hidden_ReturnsNotFound()
    {
        // Arrange
        await ResetStateAsync();
        var seeded = await SeedCommentAsync("dislike-hidden-owner@test.com", hidden: true);
        using var client = await ClientFor("dislike-hidden@test.com", "User");

        // Act
        var response = await client.PostAsync($"/api/comments/{seeded.Comment.Id}/dislike", null);

        // Assert
        response.StatusCode.ShouldBe(HttpStatusCode.NotFound);
    }

    [Fact(DisplayName = "When the author dislikes their own comment, DislikeComment returns Forbidden.")]
    public async Task DislikeComment_Author_ReturnsForbidden()
    {
        // Arrange
        await ResetStateAsync();
        var seeded = await SeedCommentAsync("dislike-author@test.com");
        using var client = await AuthorizedClient(seeded.Author.Email);

        // Act
        var response = await client.PostAsync($"/api/comments/{seeded.Comment.Id}/dislike", null);

        // Assert
        response.StatusCode.ShouldBe(HttpStatusCode.Forbidden);
    }
}
