using System.Net;
using Shouldly;

namespace PolyBucket.Api.Tests.Features.Reports.GetModeratorReportActivity;

[Collection("TestCollection")]
public class GetModeratorReportActivityIntegrationTests : ReportsIntegrationTest
{
    public GetModeratorReportActivityIntegrationTests(global::PolyBucket.Api.Tests.TestCollectionFixture testFixture) : base(testFixture)
    {
    }

    [Fact(DisplayName = "When the request is unauthenticated, GetModeratorReportActivity returns Unauthorized.")]
    public async Task GetModeratorActivity_NoToken_ReturnsUnauthorized()
    {
        // Arrange
        await ResetStateAsync();
        using var client = Factory.CreateClient();

        // Act
        var response = await client.GetAsync("/api/reports/analytics/moderator-activity");

        // Assert
        response.StatusCode.ShouldBe(HttpStatusCode.Unauthorized);
    }

    [Fact(DisplayName = "When the caller cannot view reports, GetModeratorReportActivity returns Forbidden.")]
    public async Task GetModeratorActivity_NoPermission_ReturnsForbidden()
    {
        // Arrange
        await ResetStateAsync();
        var (_, client) = await SignInUser("reports-mods-user@test.com");
        using (client)
        {
            // Act
            var response = await client.GetAsync("/api/reports/analytics/moderator-activity");

            // Assert
            response.StatusCode.ShouldBe(HttpStatusCode.Forbidden);
        }
    }

    [Fact(DisplayName = "When from date is after to date, GetModeratorReportActivity returns BadRequest.")]
    public async Task GetModeratorActivity_FromAfterTo_ReturnsBadRequest()
    {
        // Arrange
        await ResetStateAsync();
        var from = new DateTime(2024, 7, 1, 0, 0, 0, DateTimeKind.Utc);
        var to = new DateTime(2024, 6, 1, 0, 0, 0, DateTimeKind.Utc);
        var (_, client) = await SignInViewer("reports-mods-range@test.com");
        using (client)
        {
            // Act
            var response = await client.GetAsync($"/api/reports/analytics/moderator-activity?fromDate={QueryDate(from)}&toDate={QueryDate(to)}");

            // Assert
            response.StatusCode.ShouldBe(HttpStatusCode.BadRequest);
        }
    }

    [Fact(DisplayName = "When only one date bound is set, GetModeratorReportActivity returns Ok.")]
    public async Task GetModeratorActivity_SingleBound_ReturnsOk()
    {
        // Arrange
        await ResetStateAsync();
        var from = new DateTime(2024, 6, 1, 0, 0, 0, DateTimeKind.Utc);
        var (_, client) = await SignInViewer("reports-mods-from@test.com");
        using (client)
        {
            // Act
            var response = await client.GetAsync($"/api/reports/analytics/moderator-activity?fromDate={QueryDate(from)}");

            // Assert
            response.StatusCode.ShouldBe(HttpStatusCode.OK);
        }
    }

    [Fact(DisplayName = "When a resolved report exists, the moderator activity list is empty.")]
    public async Task GetModeratorActivity_ResolvedReport_ReturnsEmptyActivity()
    {
        // Arrange
        await ResetStateAsync();
        var resolverId = Guid.NewGuid();
        await SeedReport(
            description: "closed",
            isResolved: true,
            resolution: "removed",
            resolvedById: resolverId,
            resolvedAt: new DateTime(2024, 6, 2, 0, 0, 0, DateTimeKind.Utc));
        var (_, client) = await SignInViewer("reports-mods-empty@test.com");
        using (client)
        {
            // Act
            var response = await client.GetAsync("/api/reports/analytics/moderator-activity");

            // Assert
            response.StatusCode.ShouldBe(HttpStatusCode.OK);
            (await ReadBody(response)).GetProperty("activity").GetArrayLength().ShouldBe(0);
        }
    }
}
