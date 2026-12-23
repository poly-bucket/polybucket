using System.Linq;
using System.Net;
using Shouldly;

namespace PolyBucket.Api.Tests.Features.Comments.GetCommentsForTarget;

[Collection("TestCollection")]
public class GetCommentsForTargetIntegrationTests : CommentsIntegrationTest
{
    public GetCommentsForTargetIntegrationTests(TestCollectionFixture testFixture) : base(testFixture)
    {
    }

    [Fact(DisplayName = "When the request is unauthenticated, GetCommentsForTarget returns Unauthorized.")]
    public async Task GetCommentsForTarget_WithoutAuthentication_ReturnsUnauthorized()
    {
        // Arrange
        await ResetStateAsync();
        var client = Factory.CreateClient();

        // Act
        var response = await client.GetAsync($"/api/comments/target/model/{Guid.NewGuid()}");

        // Assert
        response.StatusCode.ShouldBe(HttpStatusCode.Unauthorized);
    }

    [Fact(DisplayName = "When a user lists comments, hidden comments are omitted and replies are nested.")]
    public async Task GetCommentsForTarget_PageOmitsHiddenAndNestsReplies()
    {
        // Arrange
        await ResetStateAsync();
        var seeded = await SeedCommentAsync("list-author@test.com", "visible");
        await AddCommentAsync(seeded.Author, seeded.Model.Id, "reply", seeded.Comment.Id);
        await AddCommentAsync(seeded.Author, seeded.Model.Id, "hidden", hidden: true);
        using var client = await AuthorizedClient(seeded.Author.Email);

        // Act
        var response = await client.GetAsync($"/api/comments/target/model/{seeded.Model.Id}");

        // Assert
        response.StatusCode.ShouldBe(HttpStatusCode.OK);
        var comments = (await ReadBody(response)).GetProperty("comments");
        comments.GetArrayLength().ShouldBe(1);
        comments[0].GetProperty("id").GetGuid().ShouldBe(seeded.Comment.Id);
        comments[0].GetProperty("replies").GetArrayLength().ShouldBe(1);
    }

    [Fact(DisplayName = "When comments are paged, embedded statistics still cover the full target.")]
    public async Task GetCommentsForTarget_PagedList_ReturnsFullTargetStatistics()
    {
        // Arrange
        await ResetStateAsync();
        var seeded = await SeedCommentAsync("list-stats-owner@test.com", "one");
        await AddCommentAsync(seeded.Author, seeded.Model.Id, "two");
        await AddCommentAsync(seeded.Author, seeded.Model.Id, "three");
        await AddCommentAsync(seeded.Author, seeded.Model.Id, "reply", seeded.Comment.Id);
        using var client = await AuthorizedClient(seeded.Author.Email);

        // Act
        var response = await client.GetAsync($"/api/comments/target/model/{seeded.Model.Id}?page=1&pageSize=1");

        // Assert
        response.StatusCode.ShouldBe(HttpStatusCode.OK);
        var body = await ReadBody(response);
        body.GetProperty("comments").GetArrayLength().ShouldBe(1);
        body.GetProperty("totalCount").GetInt32().ShouldBe(3);
        var statistics = body.GetProperty("statistics");
        statistics.GetProperty("totalComments").GetInt32().ShouldBe(3);
        statistics.GetProperty("totalReplies").GetInt32().ShouldBe(1);
    }

    [Fact(DisplayName = "When a user asks for hidden comments, hidden comments stay omitted.")]
    public async Task GetCommentsForTarget_IncludeHidden_UserStillOmitsHidden()
    {
        // Arrange
        await ResetStateAsync();
        var seeded = await SeedCommentAsync("list-hidden-user-owner@test.com");
        await AddCommentAsync(seeded.Author, seeded.Model.Id, "hidden", hidden: true);
        using var client = await ClientFor("list-hidden-user@test.com", "User");

        // Act
        var response = await client.GetAsync($"/api/comments/target/model/{seeded.Model.Id}?includeHidden=true");

        // Assert
        response.StatusCode.ShouldBe(HttpStatusCode.OK);
        (await ReadBody(response)).GetProperty("comments").GetArrayLength().ShouldBe(1);
    }

    [Fact(DisplayName = "When a moderator asks for hidden comments, hidden comments are included.")]
    public async Task GetCommentsForTarget_IncludeHidden_ModeratorIncludesHidden()
    {
        // Arrange
        await ResetStateAsync();
        var seeded = await SeedCommentAsync("list-hidden-mod-owner@test.com");
        var hidden = await AddCommentAsync(seeded.Author, seeded.Model.Id, "hidden", hidden: true);
        using var client = await ClientFor("list-hidden-mod@test.com", "Moderator");

        // Act
        var response = await client.GetAsync($"/api/comments/target/model/{seeded.Model.Id}?includeHidden=true");

        // Assert
        response.StatusCode.ShouldBe(HttpStatusCode.OK);
        var ids = (await ReadBody(response)).GetProperty("comments").EnumerateArray().Select(item => item.GetProperty("id").GetGuid()).ToList();
        ids.ShouldContain(seeded.Comment.Id);
        ids.ShouldContain(hidden.Id);
    }

    [Fact(DisplayName = "When the target type is unknown, GetCommentsForTarget returns BadRequest.")]
    public async Task GetCommentsForTarget_UnknownType_ReturnsBadRequest()
    {
        // Arrange
        await ResetStateAsync();
        using var client = await ClientFor("list-type@test.com", "User");

        // Act
        var response = await client.GetAsync($"/api/comments/target/printer/{Guid.NewGuid()}");

        // Assert
        response.StatusCode.ShouldBe(HttpStatusCode.BadRequest);
    }

    [Fact(DisplayName = "When the target type is report, GetCommentsForTarget returns BadRequest.")]
    public async Task GetCommentsForTarget_ReportType_ReturnsBadRequest()
    {
        // Arrange
        await ResetStateAsync();
        using var client = await ClientFor("list-report-type@test.com", "User");

        // Act
        var response = await client.GetAsync($"/api/comments/target/report/{Guid.NewGuid()}");

        // Assert
        response.StatusCode.ShouldBe(HttpStatusCode.BadRequest);
    }

    [Theory(DisplayName = "When paging is out of range, GetCommentsForTarget returns BadRequest.")]
    [InlineData("page=0")]
    [InlineData("pageSize=0")]
    [InlineData("pageSize=101")]
    public async Task GetCommentsForTarget_InvalidPage_ReturnsBadRequest(string query)
    {
        // Arrange
        await ResetStateAsync();
        using var client = await ClientFor($"list-page-{query.Replace("=", "-")}@test.com", "User");

        // Act
        var response = await client.GetAsync($"/api/comments/target/model/{Guid.NewGuid()}?{query}");

        // Assert
        response.StatusCode.ShouldBe(HttpStatusCode.BadRequest);
    }
}
