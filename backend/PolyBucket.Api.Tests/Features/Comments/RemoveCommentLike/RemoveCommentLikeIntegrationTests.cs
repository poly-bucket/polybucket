using System.Net;
using Shouldly;

namespace PolyBucket.Api.Tests.Features.Comments.RemoveCommentLike;

[Collection("TestCollection")]
public class RemoveCommentLikeIntegrationTests : CommentsIntegrationTest
{
    public RemoveCommentLikeIntegrationTests(TestCollectionFixture testFixture) : base(testFixture)
    {
    }

    [Fact(DisplayName = "When the request is unauthenticated, RemoveCommentLike returns Unauthorized.")]
    public async Task RemoveCommentLike_WithoutAuthentication_ReturnsUnauthorized()
    {
        // Arrange
        await ResetStateAsync();
        var client = Factory.CreateClient();

        // Act
        var response = await client.DeleteAsync($"/api/comments/{Guid.NewGuid()}/like");

        // Assert
        response.StatusCode.ShouldBe(HttpStatusCode.Unauthorized);
    }

    [Fact(DisplayName = "When the comment does not exist, RemoveCommentLike returns NotFound.")]
    public async Task RemoveCommentLike_Unknown_ReturnsNotFound()
    {
        // Arrange
        await ResetStateAsync();
        using var client = await ClientFor("unlike-missing@test.com", "User");

        // Act
        var response = await client.DeleteAsync($"/api/comments/{Guid.NewGuid()}/like");

        // Assert
        response.StatusCode.ShouldBe(HttpStatusCode.NotFound);
    }

    [Fact(DisplayName = "When the comment is hidden, RemoveCommentLike returns NotFound.")]
    public async Task RemoveCommentLike_Hidden_ReturnsNotFound()
    {
        // Arrange
        await ResetStateAsync();
        var seeded = await SeedCommentAsync("unlike-hidden-owner@test.com", hidden: true);
        using var client = await ClientFor("unlike-hidden@test.com", "User");

        // Act
        var response = await client.DeleteAsync($"/api/comments/{seeded.Comment.Id}/like");

        // Assert
        response.StatusCode.ShouldBe(HttpStatusCode.NotFound);
    }

    [Fact(DisplayName = "When the caller has not liked the comment, RemoveCommentLike leaves the counts unchanged.")]
    public async Task RemoveCommentLike_NoLike_ReturnsOkUnchanged()
    {
        // Arrange
        await ResetStateAsync();
        var seeded = await SeedCommentAsync("unlike-none-owner@test.com");
        using var client = await ClientFor("unlike-none@test.com", "User");

        // Act
        var response = await client.DeleteAsync($"/api/comments/{seeded.Comment.Id}/like");

        // Assert
        response.StatusCode.ShouldBe(HttpStatusCode.OK);
        var body = await ReadBody(response);
        body.GetProperty("likes").GetInt32().ShouldBe(0);
        body.GetProperty("changed").GetBoolean().ShouldBeFalse();
    }

    [Fact(DisplayName = "When the caller removes a like, the like count drops.")]
    public async Task RemoveCommentLike_AfterLike_DropsCount()
    {
        // Arrange
        await ResetStateAsync();
        var seeded = await SeedCommentAsync("unlike-drop-owner@test.com");
        using var client = await ClientFor("unlike-drop@test.com", "User");
        var like = await client.PostAsync($"/api/comments/{seeded.Comment.Id}/like", null);
        like.StatusCode.ShouldBe(HttpStatusCode.OK);

        // Act
        var response = await client.DeleteAsync($"/api/comments/{seeded.Comment.Id}/like");

        // Assert
        response.StatusCode.ShouldBe(HttpStatusCode.OK);
        (await ReadBody(response)).GetProperty("likes").GetInt32().ShouldBe(0);
    }
}
