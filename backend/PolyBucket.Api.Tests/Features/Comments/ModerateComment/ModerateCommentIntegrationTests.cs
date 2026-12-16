using System.Net;
using System.Net.Http.Json;
using Shouldly;

namespace PolyBucket.Api.Tests.Features.Comments.ModerateComment;

[Collection("TestCollection")]
public class ModerateCommentIntegrationTests : CommentsIntegrationTest
{
    public ModerateCommentIntegrationTests(TestCollectionFixture testFixture) : base(testFixture)
    {
    }

    [Fact(DisplayName = "When the request is unauthenticated, ModerateComment returns Unauthorized.")]
    public async Task ModerateComment_WithoutAuthentication_ReturnsUnauthorized()
    {
        // Arrange
        await ResetStateAsync();
        var client = Factory.CreateClient();

        // Act
        var response = await client.PostAsJsonAsync($"/api/comments/{Guid.NewGuid()}/moderate", new { reason = "spam" });

        // Assert
        response.StatusCode.ShouldBe(HttpStatusCode.Unauthorized);
    }

    [Fact(DisplayName = "When a user moderates a comment, the response is Forbidden.")]
    public async Task ModerateComment_User_ReturnsForbidden()
    {
        // Arrange
        await ResetStateAsync();
        var seeded = await SeedCommentAsync("moderate-user-owner@test.com");
        using var client = await ClientFor("moderate-user@test.com", "User");

        // Act
        var response = await client.PostAsJsonAsync($"/api/comments/{seeded.Comment.Id}/moderate", new { reason = "spam" });

        // Assert
        response.StatusCode.ShouldBe(HttpStatusCode.Forbidden);
    }

    [Fact(DisplayName = "When a moderator hides a comment, a later user read returns NotFound.")]
    public async Task ModerateComment_Moderator_HidesComment()
    {
        // Arrange
        await ResetStateAsync();
        var seeded = await SeedCommentAsync("moderate-owner@test.com");
        using var reader = await AuthorizedClient(seeded.Author.Email);
        using var moderator = await ClientFor("moderate-mod@test.com", "Moderator");

        // Act
        var response = await moderator.PostAsJsonAsync($"/api/comments/{seeded.Comment.Id}/moderate", new { reason = "spam" });
        var read = await reader.GetAsync($"/api/comments/{seeded.Comment.Id}");

        // Assert
        response.StatusCode.ShouldBe(HttpStatusCode.OK);
        (await FindCommentAsync(seeded.Comment.Id))!.IsHidden.ShouldBeTrue();
        read.StatusCode.ShouldBe(HttpStatusCode.NotFound);
    }

    [Fact(DisplayName = "When the comment does not exist, ModerateComment returns NotFound.")]
    public async Task ModerateComment_Unknown_ReturnsNotFound()
    {
        // Arrange
        await ResetStateAsync();
        using var client = await ClientFor("moderate-missing@test.com", "Moderator");

        // Act
        var response = await client.PostAsJsonAsync($"/api/comments/{Guid.NewGuid()}/moderate", new { reason = "spam" });

        // Assert
        response.StatusCode.ShouldBe(HttpStatusCode.NotFound);
    }

    [Fact(DisplayName = "When the reason is empty, ModerateComment returns BadRequest.")]
    public async Task ModerateComment_EmptyReason_ReturnsBadRequest()
    {
        // Arrange
        await ResetStateAsync();
        var seeded = await SeedCommentAsync("moderate-empty-owner@test.com");
        using var client = await ClientFor("moderate-empty@test.com", "Moderator");

        // Act
        var response = await client.PostAsJsonAsync($"/api/comments/{seeded.Comment.Id}/moderate", new { reason = "" });

        // Assert
        response.StatusCode.ShouldBe(HttpStatusCode.BadRequest);
    }
}
