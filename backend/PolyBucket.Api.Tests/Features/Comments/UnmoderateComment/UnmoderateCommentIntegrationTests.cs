using System.Net;
using Shouldly;

namespace PolyBucket.Api.Tests.Features.Comments.UnmoderateComment;

[Collection("TestCollection")]
public class UnmoderateCommentIntegrationTests : CommentsIntegrationTest
{
    public UnmoderateCommentIntegrationTests(TestCollectionFixture testFixture) : base(testFixture)
    {
    }

    [Fact(DisplayName = "When the request is unauthenticated, UnmoderateComment returns Unauthorized.")]
    public async Task UnmoderateComment_WithoutAuthentication_ReturnsUnauthorized()
    {
        // Arrange
        await ResetStateAsync();
        var client = Factory.CreateClient();

        // Act
        var response = await client.PostAsync($"/api/comments/{Guid.NewGuid()}/unmoderate", null);

        // Assert
        response.StatusCode.ShouldBe(HttpStatusCode.Unauthorized);
    }

    [Fact(DisplayName = "When a user restores a comment, the response is Forbidden.")]
    public async Task UnmoderateComment_User_ReturnsForbidden()
    {
        // Arrange
        await ResetStateAsync();
        var seeded = await SeedCommentAsync("unmoderate-user-owner@test.com", moderated: true);
        using var client = await ClientFor("unmoderate-user@test.com", "User");

        // Act
        var response = await client.PostAsync($"/api/comments/{seeded.Comment.Id}/unmoderate", null);

        // Assert
        response.StatusCode.ShouldBe(HttpStatusCode.Forbidden);
    }

    [Fact(DisplayName = "When a moderator restores a comment, a later user read returns Ok.")]
    public async Task UnmoderateComment_Moderator_RestoresComment()
    {
        // Arrange
        await ResetStateAsync();
        var seeded = await SeedCommentAsync("unmoderate-owner@test.com", moderated: true);
        using var reader = await AuthorizedClient(seeded.Author.Email);
        using var moderator = await ClientFor("unmoderate-mod@test.com", "Moderator");

        // Act
        var response = await moderator.PostAsync($"/api/comments/{seeded.Comment.Id}/unmoderate", null);
        var read = await reader.GetAsync($"/api/comments/{seeded.Comment.Id}");

        // Assert
        response.StatusCode.ShouldBe(HttpStatusCode.OK);
        (await FindCommentAsync(seeded.Comment.Id))!.IsHidden.ShouldBeFalse();
        read.StatusCode.ShouldBe(HttpStatusCode.OK);
    }

    [Fact(DisplayName = "When the comment does not exist, UnmoderateComment returns NotFound.")]
    public async Task UnmoderateComment_Unknown_ReturnsNotFound()
    {
        // Arrange
        await ResetStateAsync();
        using var client = await ClientFor("unmoderate-missing@test.com", "Moderator");

        // Act
        var response = await client.PostAsync($"/api/comments/{Guid.NewGuid()}/unmoderate", null);

        // Assert
        response.StatusCode.ShouldBe(HttpStatusCode.NotFound);
    }
}
