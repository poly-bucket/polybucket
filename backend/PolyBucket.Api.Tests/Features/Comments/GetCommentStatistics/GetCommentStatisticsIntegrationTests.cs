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

    [Fact(DisplayName = "When many comments exist, statistics aggregate likes, dislikes, last activity, and top commenters.")]
    public async Task GetCommentStatistics_AggregatesLikesAndTopCommenters()
    {
        // Arrange
        await ResetStateAsync();
        var seeded = await SeedCommentAsync("stats-rich-owner@test.com", "root");
        var frequent = await CreateTestUser("stats-frequent@test.com", Password);
        var occasional = await CreateTestUser("stats-occasional@test.com", Password);
        var older = DateTime.UtcNow.AddDays(-2);
        var newer = DateTime.UtcNow.AddHours(-1);
        await AddCommentAsync(frequent, seeded.Model.Id, "f1", likes: 3, createdAt: older);
        await AddCommentAsync(frequent, seeded.Model.Id, "f2", likes: 2, createdAt: newer);
        await AddCommentAsync(occasional, seeded.Model.Id, "o1", likes: 1, dislikes: 4);
        await AddCommentAsync(seeded.Author, seeded.Model.Id, "reply", seeded.Comment.Id, dislikes: 1);
        using var client = await AuthorizedClient(seeded.Author.Email);

        // Act
        var response = await client.GetAsync($"/api/comments/statistics/model/{seeded.Model.Id}");

        // Assert
        response.StatusCode.ShouldBe(HttpStatusCode.OK);
        var body = await ReadBody(response);
        body.GetProperty("totalComments").GetInt32().ShouldBe(4);
        body.GetProperty("totalReplies").GetInt32().ShouldBe(1);
        body.GetProperty("totalLikes").GetInt32().ShouldBe(6);
        body.GetProperty("totalDislikes").GetInt32().ShouldBe(5);
        var lastCommentAt = body.GetProperty("lastCommentAt").GetDateTime();
        lastCommentAt.ShouldBeGreaterThan(older);
        var top = body.GetProperty("topCommenters").EnumerateArray().ToList();
        top.Count.ShouldBeGreaterThanOrEqualTo(2);
        top[0].GetProperty("userId").GetGuid().ShouldBe(frequent.Id);
        top[0].GetProperty("commentCount").GetInt32().ShouldBe(2);
        top[0].GetProperty("totalLikes").GetInt32().ShouldBe(5);
        top.ShouldContain(item => item.GetProperty("userId").GetGuid() == frequent.Id && item.GetProperty("username").GetString() == frequent.Username);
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
        var author = await CreateTestUser("stats-empty-author@test.com", Password);
        var model = await ModelFactory.CreateTestModel("Empty comments model", "desc", author.Id);
        using var client = await ClientFor("stats-empty@test.com", "User");

        // Act
        var response = await client.GetAsync($"/api/comments/statistics/model/{model.Id}");

        // Assert
        response.StatusCode.ShouldBe(HttpStatusCode.OK);
        var body = await ReadBody(response);
        body.GetProperty("totalComments").GetInt32().ShouldBe(0);
        body.GetProperty("totalReplies").GetInt32().ShouldBe(0);
    }
}
