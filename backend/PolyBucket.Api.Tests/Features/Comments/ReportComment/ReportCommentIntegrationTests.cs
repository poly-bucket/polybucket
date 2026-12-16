using System.Net;
using System.Net.Http.Json;
using Shouldly;

namespace PolyBucket.Api.Tests.Features.Comments.ReportComment;

[Collection("TestCollection")]
public class ReportCommentIntegrationTests : CommentsIntegrationTest
{
    public ReportCommentIntegrationTests(TestCollectionFixture testFixture) : base(testFixture)
    {
    }

    [Fact(DisplayName = "When the request is unauthenticated, ReportComment returns Unauthorized.")]
    public async Task ReportComment_WithoutAuthentication_ReturnsUnauthorized()
    {
        // Arrange
        await ResetStateAsync();
        var client = Factory.CreateClient();

        // Act
        var response = await client.PostAsJsonAsync($"/api/comments/{Guid.NewGuid()}/report", new { reason = "spam" });

        // Assert
        response.StatusCode.ShouldBe(HttpStatusCode.Unauthorized);
    }

    [Fact(DisplayName = "When a user reports a comment, the report is stored.")]
    public async Task ReportComment_Valid_StoresReport()
    {
        // Arrange
        await ResetStateAsync();
        var seeded = await SeedCommentAsync("report-owner@test.com");
        using var client = await ClientFor("report-user@test.com", "User");

        // Act
        var response = await client.PostAsJsonAsync($"/api/comments/{seeded.Comment.Id}/report", new { reason = "spam links" });

        // Assert
        response.StatusCode.ShouldBe(HttpStatusCode.OK);
        (await CountReportsAsync(seeded.Comment.Id)).ShouldBe(1);
    }

    [Fact(DisplayName = "When the comment does not exist, ReportComment returns BadRequest.")]
    public async Task ReportComment_Unknown_ReturnsBadRequest()
    {
        // Arrange
        await ResetStateAsync();
        using var client = await ClientFor("report-missing@test.com", "User");

        // Act
        var response = await client.PostAsJsonAsync($"/api/comments/{Guid.NewGuid()}/report", new { reason = "spam" });

        // Assert
        response.StatusCode.ShouldBe(HttpStatusCode.BadRequest);
        (await ReadBody(response)).GetProperty("message").GetString().ShouldBe("Unable to report comment");
    }

    [Fact(DisplayName = "When reporting is disabled, ReportComment returns Forbidden.")]
    public async Task ReportComment_ReportingDisabled_ReturnsForbidden()
    {
        // Arrange
        await ResetStateAsync();
        var seeded = await SeedCommentAsync("report-disabled-owner@test.com");
        await SetReporting(false, true);
        using var client = await ClientFor("report-disabled@test.com", "User");

        // Act
        var response = await client.PostAsJsonAsync($"/api/comments/{seeded.Comment.Id}/report", new { reason = "spam" });

        // Assert
        response.StatusCode.ShouldBe(HttpStatusCode.Forbidden);
    }

    [Fact(DisplayName = "When report details are required and the reason is whitespace, ReportComment returns BadRequest.")]
    public async Task ReportComment_WhitespaceReason_ReturnsBadRequest()
    {
        // Arrange
        await ResetStateAsync();
        var seeded = await SeedCommentAsync("report-blank-owner@test.com");
        await SetReporting(true, true);
        using var client = await ClientFor("report-blank@test.com", "User");

        // Act
        var response = await client.PostAsJsonAsync($"/api/comments/{seeded.Comment.Id}/report", new { reason = "   " });

        // Assert
        response.StatusCode.ShouldBe(HttpStatusCode.BadRequest);
    }

    [Fact(DisplayName = "When the reason is longer than 1000 characters, ReportComment returns BadRequest.")]
    public async Task ReportComment_ReasonTooLong_ReturnsBadRequest()
    {
        // Arrange
        await ResetStateAsync();
        var seeded = await SeedCommentAsync("report-long-owner@test.com");
        using var client = await ClientFor("report-long@test.com", "User");

        // Act
        var response = await client.PostAsJsonAsync($"/api/comments/{seeded.Comment.Id}/report", new { reason = new string('a', CommentLimits.MaxReasonLength + 1) });

        // Assert
        response.StatusCode.ShouldBe(HttpStatusCode.BadRequest);
    }
}
