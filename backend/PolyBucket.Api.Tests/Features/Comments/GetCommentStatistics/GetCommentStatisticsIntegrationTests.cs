using System.Linq;
using System.Net;
using Shouldly;

namespace PolyBucket.Api.Tests.Features.Comments.GetCommentStatistics;

[Collection("TestCollection")]
public class GetCommentStatisticsIntegrationTests : CommentsIntegrationTest
{
    public GetCommentStatisticsIntegrationTests(TestCollectionFixture testFixture) : base(testFixture)
    {
    }

    [Fact(DisplayName = "When the request is unauthenticated, GetCommentStatistics returns Unauthorized.")]
    public async Task GetCommentStatistics_WithoutAuthentication_ReturnsUnauthorized()
    {
        // Arrange
        await ResetStateAsync();
        var client = Factory.CreateClient();

        // Act
        var response = await client.GetAsync($"/api/comments/statistics/model/{Guid.NewGuid()}");

        // Assert
        response.StatusCode.ShouldBe(HttpStatusCode.Unauthorized);
    }

    [Fact(DisplayName = "When statistics are requested, totals split comments and replies and hidden authors are omitted.")]
    public async Task GetCommentStatistics_SplitsTotalsAndOmitsHiddenCommenters()
    {
        // Arrange
        await ResetStateAsync();
        var seeded = await SeedCommentAsync("stats-author@test.com", "visible");
        await AddCommentAsync(seeded.Author, seeded.Model.Id, "reply", seeded.Comment.Id);
        var other = await CreateTestUser("stats-hidden@test.com", Password);
        await AddCommentAsync(other, seeded.Model.Id, "hidden", hidden: true, moderated: true);
        using var client = await AuthorizedClient(seeded.Author.Email);

        // Act
        var response = await client.GetAsync($"/api/comments/statistics/model/{seeded.Model.Id}");

        // Assert
        response.StatusCode.ShouldBe(HttpStatusCode.OK);
        var body = await ReadBody(response);
        body.GetProperty("totalComments").GetInt32().ShouldBe(2);
        body.GetProperty("totalReplies").GetInt32().ShouldBe(1);
        body.GetProperty("moderatedComments").GetInt32().ShouldBe(1);
        var commenters = body.GetProperty("topCommenters").EnumerateArray().Select(item => item.GetProperty("userId").GetGuid()).ToList();
        commenters.ShouldContain(seeded.Author.Id);
        commenters.ShouldNotContain(other.Id);
    }

    [Fact(DisplayName = "When the target type is unknown, GetCommentStatistics returns BadRequest.")]
    public async Task GetCommentStatistics_UnknownType_ReturnsBadRequest()
    {
        // Arrange
        await ResetStateAsync();
        using var client = await ClientFor("stats-type@test.com", "User");

        // Act
        var response = await client.GetAsync($"/api/comments/statistics/printer/{Guid.NewGuid()}");

        // Assert
        response.StatusCode.ShouldBe(HttpStatusCode.BadRequest);
    }

    [Fact(DisplayName = "When the target has no comments, GetCommentStatistics returns zero totals.")]
    public async Task GetCommentStatistics_UnknownTarget_ReturnsZeros()
    {
        // Arrange
        await ResetStateAsync();
        using var client = await ClientFor("stats-empty@test.com", "User");

        // Act
        var response = await client.GetAsync($"/api/comments/statistics/model/{Guid.NewGuid()}");

        // Assert
        response.StatusCode.ShouldBe(HttpStatusCode.OK);
        var body = await ReadBody(response);
        body.GetProperty("totalComments").GetInt32().ShouldBe(0);
        body.GetProperty("totalReplies").GetInt32().ShouldBe(0);
    }
}
