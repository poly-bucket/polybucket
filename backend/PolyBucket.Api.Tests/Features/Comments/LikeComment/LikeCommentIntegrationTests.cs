using System.Net;
using Shouldly;

namespace PolyBucket.Api.Tests.Features.Comments.LikeComment;

[Collection("TestCollection")]
public class LikeCommentIntegrationTests : CommentsIntegrationTest
{
    public LikeCommentIntegrationTests(TestCollectionFixture testFixture) : base(testFixture)
    {
    }

    [Fact(DisplayName = "When the request is unauthenticated, LikeComment returns Unauthorized.")]
    public async Task LikeComment_WithoutAuthentication_ReturnsUnauthorized()
    {
        // Arrange
        await ResetStateAsync();
        var client = Factory.CreateClient();

        // Act
        var response = await client.PostAsync($"/api/comments/{Guid.NewGuid()}/like", null);

        // Assert
        response.StatusCode.ShouldBe(HttpStatusCode.Unauthorized);
    }

    [Fact(DisplayName = "When the comment does not exist, LikeComment returns NotFound.")]
    public async Task LikeComment_Unknown_ReturnsNotFound()
    {
        // Arrange
        await ResetStateAsync();
        using var client = await ClientFor("like-missing@test.com", "User");

        // Act
        var response = await client.PostAsync($"/api/comments/{Guid.NewGuid()}/like", null);

        // Assert
        response.StatusCode.ShouldBe(HttpStatusCode.NotFound);
    }

    [Fact(DisplayName = "When the comment is hidden, LikeComment returns NotFound.")]
    public async Task LikeComment_Hidden_ReturnsNotFound()
    {
        // Arrange
        await ResetStateAsync();
        var seeded = await SeedCommentAsync("like-hidden-owner@test.com", hidden: true);
        using var client = await ClientFor("like-hidden@test.com", "User");

        // Act
        var response = await client.PostAsync($"/api/comments/{seeded.Comment.Id}/like", null);

        // Assert
        response.StatusCode.ShouldBe(HttpStatusCode.NotFound);
    }
}
