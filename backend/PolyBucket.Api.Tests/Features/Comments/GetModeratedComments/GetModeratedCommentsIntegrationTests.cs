using System.Net;
using Shouldly;

namespace PolyBucket.Api.Tests.Features.Comments.GetModeratedComments;

[Collection("TestCollection")]
public class GetModeratedCommentsIntegrationTests : CommentsIntegrationTest
{
    public GetModeratedCommentsIntegrationTests(TestCollectionFixture testFixture) : base(testFixture)
    {
    }

    [Fact(DisplayName = "When the request is unauthenticated, GetModeratedComments returns Unauthorized.")]
    public async Task GetModeratedComments_WithoutAuthentication_ReturnsUnauthorized()
    {
        // Arrange
        await ResetStateAsync();
        var client = Factory.CreateClient();

        // Act
        var response = await client.GetAsync("/api/comments/moderated");

        // Assert
        response.StatusCode.ShouldBe(HttpStatusCode.Unauthorized);
    }

    [Fact(DisplayName = "When a user lists moderated comments, the response is Forbidden.")]
    public async Task GetModeratedComments_User_ReturnsForbidden()
    {
        // Arrange
        await ResetStateAsync();
        using var client = await ClientFor("moderated-user@test.com", "User");

        // Act
        var response = await client.GetAsync("/api/comments/moderated");

        // Assert
        response.StatusCode.ShouldBe(HttpStatusCode.Forbidden);
    }

    [Fact(DisplayName = "When a moderator lists moderated comments, the newest moderated comment is first.")]
    public async Task GetModeratedComments_Moderator_ReturnsNewestFirst()
    {
        // Arrange
        await ResetStateAsync();
        var seeded = await SeedCommentAsync("moderated-owner@test.com");
        var older = await AddCommentAsync(seeded.Author, seeded.Model.Id, "older", moderated: true, moderatedAt: DateTime.UtcNow.AddHours(-2));
        var newer = await AddCommentAsync(seeded.Author, seeded.Model.Id, "newer", moderated: true, moderatedAt: DateTime.UtcNow);
        using var client = await ClientFor("moderated-mod@test.com", "Moderator");

        // Act
        var response = await client.GetAsync("/api/comments/moderated");

        // Assert
        response.StatusCode.ShouldBe(HttpStatusCode.OK);
        var comments = (await ReadBody(response)).EnumerateArray().ToList();
        comments[0].GetProperty("id").GetGuid().ShouldBe(newer.Id);
        comments.ShouldContain(item => item.GetProperty("id").GetGuid() == older.Id);
    }

    [Theory(DisplayName = "When paging is out of range, GetModeratedComments returns BadRequest.")]
    [InlineData("page=0")]
    [InlineData("pageSize=101")]
    public async Task GetModeratedComments_InvalidPage_ReturnsBadRequest(string query)
    {
        // Arrange
        await ResetStateAsync();
        using var client = await ClientFor($"moderated-page-{query.Replace("=", "-")}@test.com", "Moderator");

        // Act
        var response = await client.GetAsync($"/api/comments/moderated?{query}");

        // Assert
        response.StatusCode.ShouldBe(HttpStatusCode.BadRequest);
    }
}
