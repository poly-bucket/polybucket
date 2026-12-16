using System.Net;
using Shouldly;

namespace PolyBucket.Api.Tests.Features.Comments.GetUserCommentStatistics;

[Collection("TestCollection")]
public class GetUserCommentStatisticsIntegrationTests : CommentsIntegrationTest
{
    public GetUserCommentStatisticsIntegrationTests(TestCollectionFixture testFixture) : base(testFixture)
    {
    }

    [Fact(DisplayName = "When the request is unauthenticated, GetUserCommentStatistics returns Unauthorized.")]
    public async Task GetUserCommentStatistics_WithoutAuthentication_ReturnsUnauthorized()
    {
        // Arrange
        await ResetStateAsync();
        var client = Factory.CreateClient();

        // Act
        var response = await client.GetAsync($"/api/comments/user/{Guid.NewGuid()}/statistics");

        // Assert
        response.StatusCode.ShouldBe(HttpStatusCode.Unauthorized);
    }

    [Fact(DisplayName = "When user statistics are requested, moderated comments are included.")]
    public async Task GetUserCommentStatistics_IncludesModerated()
    {
        // Arrange
        await ResetStateAsync();
        var seeded = await SeedCommentAsync("user-stats@test.com", "visible");
        await AddCommentAsync(seeded.Author, seeded.Model.Id, "moderated", moderated: true);
        using var client = await AuthorizedClient(seeded.Author.Email);

        // Act
        var response = await client.GetAsync($"/api/comments/user/{seeded.Author.Id}/statistics");

        // Assert
        response.StatusCode.ShouldBe(HttpStatusCode.OK);
        var body = await ReadBody(response);
        body.GetProperty("totalComments").GetInt32().ShouldBe(2);
        body.GetProperty("moderatedComments").GetInt32().ShouldBe(1);
    }

    [Fact(DisplayName = "When the user does not exist, GetUserCommentStatistics returns zero totals.")]
    public async Task GetUserCommentStatistics_UnknownUser_ReturnsZeros()
    {
        // Arrange
        await ResetStateAsync();
        using var client = await ClientFor("user-stats-empty@test.com", "User");

        // Act
        var response = await client.GetAsync($"/api/comments/user/{Guid.NewGuid()}/statistics");

        // Assert
        response.StatusCode.ShouldBe(HttpStatusCode.OK);
        (await ReadBody(response)).GetProperty("totalComments").GetInt32().ShouldBe(0);
    }
}
