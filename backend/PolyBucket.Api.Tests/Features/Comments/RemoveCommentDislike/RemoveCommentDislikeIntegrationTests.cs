using System.Net;
using Shouldly;

namespace PolyBucket.Api.Tests.Features.Comments.RemoveCommentDislike;

[Collection("TestCollection")]
public class RemoveCommentDislikeIntegrationTests : CommentsIntegrationTest
{
    public RemoveCommentDislikeIntegrationTests(TestCollectionFixture testFixture) : base(testFixture)
    {
    }

    [Fact(DisplayName = "When the request is unauthenticated, RemoveCommentDislike returns Unauthorized.")]
    public async Task RemoveCommentDislike_WithoutAuthentication_ReturnsUnauthorized()
    {
        // Arrange
        await ResetStateAsync();
        var client = Factory.CreateClient();

        // Act
        var response = await client.DeleteAsync($"/api/comments/{Guid.NewGuid()}/dislike");

        // Assert
        response.StatusCode.ShouldBe(HttpStatusCode.Unauthorized);
    }

    [Fact(DisplayName = "When the comment does not exist, RemoveCommentDislike returns NotFound.")]
    public async Task RemoveCommentDislike_Unknown_ReturnsNotFound()
    {
        // Arrange
        await ResetStateAsync();
        using var client = await ClientFor("undislike-missing@test.com", "User");

        // Act
        var response = await client.DeleteAsync($"/api/comments/{Guid.NewGuid()}/dislike");

        // Assert
        response.StatusCode.ShouldBe(HttpStatusCode.NotFound);
    }

    [Fact(DisplayName = "When the comment is hidden, RemoveCommentDislike returns NotFound.")]
    public async Task RemoveCommentDislike_Hidden_ReturnsNotFound()
    {
        // Arrange
        await ResetStateAsync();
        var seeded = await SeedCommentAsync("undislike-hidden-owner@test.com", hidden: true);
        using var client = await ClientFor("undislike-hidden@test.com", "User");

        // Act
        var response = await client.DeleteAsync($"/api/comments/{seeded.Comment.Id}/dislike");

        // Assert
        response.StatusCode.ShouldBe(HttpStatusCode.NotFound);
    }
}
