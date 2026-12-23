using System.Linq;
using System.Net;
using System.Net.Http.Json;
using Microsoft.EntityFrameworkCore;
using PolyBucket.Database.Entities.Comments;
using PolyBucket.Database.Entities.Reports;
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
        var response = await client.PostAsJsonAsync($"/api/comments/{Guid.NewGuid()}/report", new { reason = "Spam", description = "spam" });

        // Assert
        response.StatusCode.ShouldBe(HttpStatusCode.Unauthorized);
    }

    [Fact(DisplayName = "When a user reports a comment, the categorized reason and description are stored.")]
    public async Task ReportComment_Valid_StoresReport()
    {
        // Arrange
        await ResetStateAsync();
        var seeded = await SeedCommentAsync("report-owner@test.com");
        using var client = await ClientFor("report-user@test.com", "User");

        // Act
        var response = await client.PostAsJsonAsync(
            $"/api/comments/{seeded.Comment.Id}/report",
            new { reason = "Spam", description = "spam links" });

        // Assert
        response.StatusCode.ShouldBe(HttpStatusCode.OK);
        (await CountReportsAsync(seeded.Comment.Id)).ShouldBe(1);
        var stored = await DbContext.Reports.AsNoTracking().SingleAsync(r => r.TargetId == seeded.Comment.Id);
        stored.Reason.ShouldBe(ReportReason.Spam);
        stored.Description.ShouldBe("spam links");
    }

    [Fact(DisplayName = "When the comment does not exist, ReportComment returns NotFound.")]
    public async Task ReportComment_Unknown_ReturnsNotFound()
    {
        // Arrange
        await ResetStateAsync();
        using var client = await ClientFor("report-missing@test.com", "User");

        // Act
        var response = await client.PostAsJsonAsync(
            $"/api/comments/{Guid.NewGuid()}/report",
            new { reason = "Spam", description = "spam" });

        // Assert
        response.StatusCode.ShouldBe(HttpStatusCode.NotFound);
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
        var response = await client.PostAsJsonAsync(
            $"/api/comments/{seeded.Comment.Id}/report",
            new { reason = "Spam", description = "spam" });

        // Assert
        response.StatusCode.ShouldBe(HttpStatusCode.Forbidden);
    }

    [Fact(DisplayName = "When report details are required and the description is whitespace, ReportComment returns BadRequest.")]
    public async Task ReportComment_WhitespaceDescription_ReturnsBadRequest()
    {
        // Arrange
        await ResetStateAsync();
        var seeded = await SeedCommentAsync("report-blank-owner@test.com");
        await SetReporting(true, true);
        using var client = await ClientFor("report-blank@test.com", "User");

        // Act
        var response = await client.PostAsJsonAsync(
            $"/api/comments/{seeded.Comment.Id}/report",
            new { reason = "Spam", description = "   " });

        // Assert
        response.StatusCode.ShouldBe(HttpStatusCode.BadRequest);
    }

    [Fact(DisplayName = "When the description is longer than 1000 characters, ReportComment returns BadRequest.")]
    public async Task ReportComment_DescriptionTooLong_ReturnsBadRequest()
    {
        // Arrange
        await ResetStateAsync();
        var seeded = await SeedCommentAsync("report-long-owner@test.com");
        using var client = await ClientFor("report-long@test.com", "User");

        // Act
        var response = await client.PostAsJsonAsync(
            $"/api/comments/{seeded.Comment.Id}/report",
            new { reason = "Spam", description = new string('a', CommentLimits.MaxReasonLength + 1) });

        // Assert
        response.StatusCode.ShouldBe(HttpStatusCode.BadRequest);
    }
}