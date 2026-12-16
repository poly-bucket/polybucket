using System.Net;
using Shouldly;

namespace PolyBucket.Api.Tests.Features.Comments.GetComment;

[Collection("TestCollection")]
public class GetCommentIntegrationTests : CommentsIntegrationTest
{
    public GetCommentIntegrationTests(TestCollectionFixture testFixture) : base(testFixture)
    {
    }

    [Fact(DisplayName = "When the request is unauthenticated, GetComment returns Unauthorized.")]
    public async Task GetComment_WithoutAuthentication_ReturnsUnauthorized()
    {
        // Arrange
        await ResetStateAsync();
        var client = Factory.CreateClient();

        // Act
        var response = await client.GetAsync($"/api/comments/{Guid.NewGuid()}");

        // Assert
        response.StatusCode.ShouldBe(HttpStatusCode.Unauthorized);
    }

    [Fact(DisplayName = "When a user gets a comment, the replies are included.")]
    public async Task GetComment_WithReplies_ReturnsOk()
    {
        // Arrange
        await ResetStateAsync();
        var seeded = await SeedCommentAsync("get-author@test.com", "top");
        await AddCommentAsync(seeded.Author, seeded.Model.Id, "reply", seeded.Comment.Id);
        using var client = await AuthorizedClient(seeded.Author.Email);

        // Act
        var response = await client.GetAsync($"/api/comments/{seeded.Comment.Id}");

        // Assert
        response.StatusCode.ShouldBe(HttpStatusCode.OK);
        (await ReadBody(response)).GetProperty("replies").GetArrayLength().ShouldBe(1);
    }

    [Fact(DisplayName = "When a user gets a hidden comment, the response is NotFound.")]
    public async Task GetComment_Hidden_UserReturnsNotFound()
    {
        // Arrange
        await ResetStateAsync();
        var seeded = await SeedCommentAsync("get-hidden-owner@test.com", hidden: true);
        using var client = await ClientFor("get-hidden-user@test.com", "User");

        // Act
        var response = await client.GetAsync($"/api/comments/{seeded.Comment.Id}");

        // Assert
        response.StatusCode.ShouldBe(HttpStatusCode.NotFound);
    }

    [Fact(DisplayName = "When a moderator gets a hidden comment, the comment is returned.")]
    public async Task GetComment_Hidden_ModeratorReturnsOk()
    {
        // Arrange
        await ResetStateAsync();
        var seeded = await SeedCommentAsync("get-hidden-mod-owner@test.com", hidden: true);
        using var client = await ClientFor("get-hidden-mod@test.com", "Moderator");

        // Act
        var response = await client.GetAsync($"/api/comments/{seeded.Comment.Id}");

        // Assert
        response.StatusCode.ShouldBe(HttpStatusCode.OK);
        (await ReadBody(response)).GetProperty("id").GetGuid().ShouldBe(seeded.Comment.Id);
    }

    [Fact(DisplayName = "When the comment does not exist, GetComment returns NotFound.")]
    public async Task GetComment_Unknown_ReturnsNotFound()
    {
        // Arrange
        await ResetStateAsync();
        using var client = await ClientFor("get-missing@test.com", "User");

        // Act
        var response = await client.GetAsync($"/api/comments/{Guid.NewGuid()}");

        // Assert
        response.StatusCode.ShouldBe(HttpStatusCode.NotFound);
    }
}
