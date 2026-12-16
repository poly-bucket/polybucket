using System.Net;
using Shouldly;

namespace PolyBucket.Api.Tests.Features.Reports.GetUnresolvedReports;

[Collection("TestCollection")]
public class GetUnresolvedReportsIntegrationTests : ReportsIntegrationTest
{
    public GetUnresolvedReportsIntegrationTests(global::PolyBucket.Api.Tests.TestCollectionFixture testFixture) : base(testFixture)
    {
    }

    [Fact(DisplayName = "When the request is unauthenticated, GetUnresolvedReports returns Unauthorized.")]
    public async Task GetUnresolvedReports_NoToken_ReturnsUnauthorized()
    {
        // Arrange
        await ResetStateAsync();
        using var client = Factory.CreateClient();

        // Act
        var response = await client.GetAsync("/api/reports/unresolved");

        // Assert
        response.StatusCode.ShouldBe(HttpStatusCode.Unauthorized);
    }

    [Fact(DisplayName = "When the caller cannot view reports, GetUnresolvedReports returns Forbidden.")]
    public async Task GetUnresolvedReports_NoPermission_ReturnsForbidden()
    {
        // Arrange
        await ResetStateAsync();
        var (_, client) = await SignInUser("reports-open-user@test.com");
        using (client)
        {
            // Act
            var response = await client.GetAsync("/api/reports/unresolved");

            // Assert
            response.StatusCode.ShouldBe(HttpStatusCode.Forbidden);
        }
    }

    [Fact(DisplayName = "GetUnresolvedReports returns only unresolved reports, newest first.")]
    public async Task GetUnresolvedReports_FiltersAndOrders()
    {
        // Arrange
        await ResetStateAsync();
        var older = await SeedReport(createdAt: new DateTime(2024, 1, 1, 0, 0, 0, DateTimeKind.Utc), description: "older");
        var newer = await SeedReport(createdAt: new DateTime(2024, 6, 1, 0, 0, 0, DateTimeKind.Utc), description: "newer");
        await SeedReport(description: "closed", isResolved: true, resolution: "done");
        var (_, client) = await SignInViewer("reports-open-view@test.com");
        using (client)
        {
            // Act
            var response = await client.GetAsync("/api/reports/unresolved");

            // Assert
            response.StatusCode.ShouldBe(HttpStatusCode.OK);
            var reports = await ReadBody(response);
            reports.GetArrayLength().ShouldBe(2);
            reports[0].GetProperty("id").GetGuid().ShouldBe(newer.Id);
            reports[1].GetProperty("id").GetGuid().ShouldBe(older.Id);
        }
    }

    [Fact(DisplayName = "When every report is resolved, GetUnresolvedReports returns an empty list.")]
    public async Task GetUnresolvedReports_AllResolved_ReturnsEmpty()
    {
        // Arrange
        await ResetStateAsync();
        await SeedReport(isResolved: true, resolution: "done");
        var (_, client) = await SignInViewer("reports-open-empty@test.com");
        using (client)
        {
            // Act
            var response = await client.GetAsync("/api/reports/unresolved");

            // Assert
            response.StatusCode.ShouldBe(HttpStatusCode.OK);
            (await ReadBody(response)).GetArrayLength().ShouldBe(0);
        }
    }
}
