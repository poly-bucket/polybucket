using System.Net;
using Shouldly;

namespace PolyBucket.Api.Tests.Features.Reports.GetTopReportedComments;

[Collection("TestCollection")]
public class GetTopReportedCommentsIntegrationTests : ReportsIntegrationTest
{
    public GetTopReportedCommentsIntegrationTests(global::PolyBucket.Api.Tests.TestCollectionFixture testFixture) : base(testFixture)
    {
    }

    [Fact(DisplayName = "When the request is unauthenticated, GetTopReportedComments returns Unauthorized.")]
    public async Task GetTopReportedComments_NoToken_ReturnsUnauthorized()
    {
        // Arrange
        await ResetStateAsync();
        using var client = Factory.CreateClient();

        // Act
        var response = await client.GetAsync("/api/reports/analytics/top-comments");

        // Assert
        response.StatusCode.ShouldBe(HttpStatusCode.Unauthorized);
    }

    [Fact(DisplayName = "When the caller cannot view reports, GetTopReportedComments returns Forbidden.")]
    public async Task GetTopReportedComments_NoPermission_ReturnsForbidden()
    {
        // Arrange
        await ResetStateAsync();
        var (_, client) = await SignInUser("reports-top-comments-user@test.com");
        using (client)
        {
            // Act
            var response = await client.GetAsync("/api/reports/analytics/top-comments");

            // Assert
            response.StatusCode.ShouldBe(HttpStatusCode.Forbidden);
        }
    }

    [Theory(DisplayName = "A limit outside 1 to 100 returns BadRequest.")]
    [InlineData(0)]
    [InlineData(101)]
    public async Task GetTopReportedComments_InvalidLimit_ReturnsBadRequest(int limit)
    {
        // Arrange
        await ResetStateAsync();
        var (_, client) = await SignInViewer($"reports-top-comments-bad-{limit}@test.com");
        using (client)
        {
            // Act
            var response = await client.GetAsync($"/api/reports/analytics/top-comments?limit={limit}");

            // Assert
            response.StatusCode.ShouldBe(HttpStatusCode.BadRequest);
        }
    }

    [Theory(DisplayName = "Limits 1 and 100 return Ok.")]
    [InlineData(1)]
    [InlineData(100)]
    public async Task GetTopReportedComments_BoundaryLimit_ReturnsOk(int limit)
    {
        // Arrange
        await ResetStateAsync();
        var (_, client) = await SignInViewer($"reports-top-comments-ok-{limit}@test.com");
        using (client)
        {
            // Act
            var response = await client.GetAsync($"/api/reports/analytics/top-comments?limit={limit}");

            // Assert
            response.StatusCode.ShouldBe(HttpStatusCode.OK);
        }
    }

    [Fact(DisplayName = "When the limit is omitted, GetTopReportedComments returns Ok.")]
    public async Task GetTopReportedComments_DefaultLimit_ReturnsOk()
    {
        // Arrange
        await ResetStateAsync();
        var (_, client) = await SignInViewer("reports-top-comments-default@test.com");
        using (client)
        {
            // Act
            var response = await client.GetAsync("/api/reports/analytics/top-comments");

            // Assert
            response.StatusCode.ShouldBe(HttpStatusCode.OK);
        }
    }

    [Fact(DisplayName = "When reports exist, the top comments list is empty.")]
    public async Task GetTopReportedComments_Seeded_ReturnsEmptyItems()
    {
        // Arrange
        await ResetStateAsync();
        await SeedReport(type: ReportType.Comment, description: "comment report");
        var (_, client) = await SignInViewer("reports-top-comments-empty@test.com");
        using (client)
        {
            // Act
            var response = await client.GetAsync("/api/reports/analytics/top-comments");

            // Assert
            response.StatusCode.ShouldBe(HttpStatusCode.OK);
            (await ReadBody(response)).GetProperty("items").GetArrayLength().ShouldBe(0);
        }
    }
}
