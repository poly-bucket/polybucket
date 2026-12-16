using System.Net;
using System.Text.Json;
using Shouldly;

namespace PolyBucket.Api.Tests.Features.Reports.GetReportsAnalytics;

[Collection("TestCollection")]
public class GetReportsAnalyticsIntegrationTests : ReportsIntegrationTest
{
    private static readonly DateTime Before = new(2024, 1, 1, 0, 0, 0, DateTimeKind.Utc);
    private static readonly DateTime Inside = new(2024, 6, 15, 12, 0, 0, DateTimeKind.Utc);
    private static readonly DateTime After = new(2024, 12, 1, 0, 0, 0, DateTimeKind.Utc);
    private static readonly DateTime From = new(2024, 6, 1, 0, 0, 0, DateTimeKind.Utc);
    private static readonly DateTime To = new(2024, 7, 1, 0, 0, 0, DateTimeKind.Utc);

    public GetReportsAnalyticsIntegrationTests(global::PolyBucket.Api.Tests.TestCollectionFixture testFixture) : base(testFixture)
    {
    }

    [Fact(DisplayName = "When the request is unauthenticated, GetReportsAnalytics returns Unauthorized.")]
    public async Task GetReportsAnalytics_NoToken_ReturnsUnauthorized()
    {
        // Arrange
        await ResetStateAsync();
        using var client = Factory.CreateClient();

        // Act
        var response = await client.GetAsync("/api/reports/analytics");

        // Assert
        response.StatusCode.ShouldBe(HttpStatusCode.Unauthorized);
    }

    [Fact(DisplayName = "When the caller cannot view reports, GetReportsAnalytics returns Forbidden.")]
    public async Task GetReportsAnalytics_NoPermission_ReturnsForbidden()
    {
        // Arrange
        await ResetStateAsync();
        var (_, client) = await SignInUser("reports-analytics-user@test.com");
        using (client)
        {
            // Act
            var response = await client.GetAsync("/api/reports/analytics");

            // Assert
            response.StatusCode.ShouldBe(HttpStatusCode.Forbidden);
        }
    }

    [Fact(DisplayName = "When from date is after to date, GetReportsAnalytics returns BadRequest.")]
    public async Task GetReportsAnalytics_FromAfterTo_ReturnsBadRequest()
    {
        // Arrange
        await ResetStateAsync();
        var (_, client) = await SignInViewer("reports-analytics-range@test.com");
        using (client)
        {
            // Act
            var response = await client.GetAsync($"/api/reports/analytics?fromDate={QueryDate(To)}&toDate={QueryDate(From)}");

            // Assert
            response.StatusCode.ShouldBe(HttpStatusCode.BadRequest);
        }
    }

    [Fact(DisplayName = "GetReportsAnalytics counts every report and leaves the stub lists empty.")]
    public async Task GetReportsAnalytics_AllReports_CountsAndEmptyLists()
    {
        // Arrange
        await ResetStateAsync();
        await SeedWindowAsync();
        var (_, client) = await SignInViewer("reports-analytics-all@test.com");
        using (client)
        {
            // Act
            var response = await client.GetAsync("/api/reports/analytics");

            // Assert
            response.StatusCode.ShouldBe(HttpStatusCode.OK);
            var body = await ReadBody(response);
            AssertCounts(body, total: 3, active: 2, resolved: 1);
            body.GetProperty("dismissedReports").GetInt32().ShouldBe(0);
            body.GetProperty("archivedReports").GetInt32().ShouldBe(0);
            body.GetProperty("dailyTrends").GetArrayLength().ShouldBe(0);
            body.GetProperty("weeklyTrends").GetArrayLength().ShouldBe(0);
            body.GetProperty("monthlyTrends").GetArrayLength().ShouldBe(0);
            body.GetProperty("topReportedModels").GetArrayLength().ShouldBe(0);
            body.GetProperty("topReportedUsers").GetArrayLength().ShouldBe(0);
            body.GetProperty("topReportedComments").GetArrayLength().ShouldBe(0);
            body.GetProperty("reasonStatistics").GetArrayLength().ShouldBe(0);
            body.GetProperty("typeStatistics").GetArrayLength().ShouldBe(0);
            body.GetProperty("moderatorActivity").GetArrayLength().ShouldBe(0);
        }
    }

    [Fact(DisplayName = "A from date keeps reports created at or after that instant.")]
    public async Task GetReportsAnalytics_FromDate_ExcludesEarlierReports()
    {
        // Arrange
        await ResetStateAsync();
        await SeedWindowAsync();
        var (_, client) = await SignInViewer("reports-analytics-from@test.com");
        using (client)
        {
            // Act
            var response = await client.GetAsync($"/api/reports/analytics?fromDate={QueryDate(From)}");

            // Assert
            response.StatusCode.ShouldBe(HttpStatusCode.OK);
            AssertCounts(await ReadBody(response), total: 2, active: 1, resolved: 1);
        }
    }

    [Fact(DisplayName = "A to date keeps reports created at or before that instant.")]
    public async Task GetReportsAnalytics_ToDate_ExcludesLaterReports()
    {
        // Arrange
        await ResetStateAsync();
        await SeedWindowAsync();
        var (_, client) = await SignInViewer("reports-analytics-to@test.com");
        using (client)
        {
            // Act
            var response = await client.GetAsync($"/api/reports/analytics?toDate={QueryDate(To)}");

            // Assert
            response.StatusCode.ShouldBe(HttpStatusCode.OK);
            AssertCounts(await ReadBody(response), total: 2, active: 1, resolved: 1);
        }
    }

    [Fact(DisplayName = "Equal date bounds include the report created at that instant.")]
    public async Task GetReportsAnalytics_EqualBounds_IncludesInstant()
    {
        // Arrange
        await ResetStateAsync();
        await SeedWindowAsync();
        var (_, client) = await SignInViewer("reports-analytics-equal@test.com");
        using (client)
        {
            // Act
            var response = await client.GetAsync($"/api/reports/analytics?fromDate={QueryDate(Inside)}&toDate={QueryDate(Inside)}");

            // Assert
            response.StatusCode.ShouldBe(HttpStatusCode.OK);
            AssertCounts(await ReadBody(response), total: 1, active: 0, resolved: 1);
        }
    }

    private async Task SeedWindowAsync()
    {
        await SeedReport(createdAt: Before, description: "before");
        await SeedReport(createdAt: Inside, description: "inside", isResolved: true, resolution: "done");
        await SeedReport(createdAt: After, description: "after");
    }

    private static void AssertCounts(JsonElement body, int total, int active, int resolved)
    {
        body.GetProperty("totalReports").GetInt32().ShouldBe(total);
        body.GetProperty("activeReports").GetInt32().ShouldBe(active);
        body.GetProperty("resolvedReports").GetInt32().ShouldBe(resolved);
    }
}
