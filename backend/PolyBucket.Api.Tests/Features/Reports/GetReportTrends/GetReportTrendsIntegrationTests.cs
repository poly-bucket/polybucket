using System.Net;
using Shouldly;

namespace PolyBucket.Api.Tests.Features.Reports.GetReportTrends;

[Collection("TestCollection")]
public class GetReportTrendsIntegrationTests : ReportsIntegrationTest
{
    public GetReportTrendsIntegrationTests(global::PolyBucket.Api.Tests.TestCollectionFixture testFixture) : base(testFixture)
    {
    }

    [Fact(DisplayName = "When the request is unauthenticated, GetReportTrends returns Unauthorized.")]
    public async Task GetReportTrends_NoToken_ReturnsUnauthorized()
    {
        // Arrange
        await ResetStateAsync();
        using var client = Factory.CreateClient();

        // Act
        var response = await client.GetAsync("/api/reports/analytics/trends");

        // Assert
        response.StatusCode.ShouldBe(HttpStatusCode.Unauthorized);
    }

    [Fact(DisplayName = "When the caller cannot view reports, GetReportTrends returns Forbidden.")]
    public async Task GetReportTrends_NoPermission_ReturnsForbidden()
    {
        // Arrange
        await ResetStateAsync();
        var (_, client) = await SignInUser("reports-trends-user@test.com");
        using (client)
        {
            // Act
            var response = await client.GetAsync("/api/reports/analytics/trends");

            // Assert
            response.StatusCode.ShouldBe(HttpStatusCode.Forbidden);
        }
    }

    [Theory(DisplayName = "Days outside 1 to 365 return BadRequest.")]
    [InlineData(0)]
    [InlineData(366)]
    public async Task GetReportTrends_InvalidDays_ReturnsBadRequest(int days)
    {
        // Arrange
        await ResetStateAsync();
        var (_, client) = await SignInViewer($"reports-trends-days-{days}@test.com");
        using (client)
        {
            // Act
            var response = await client.GetAsync($"/api/reports/analytics/trends?days={days}");

            // Assert
            response.StatusCode.ShouldBe(HttpStatusCode.BadRequest);
        }
    }

    [Fact(DisplayName = "A period other than daily, weekly, or monthly returns BadRequest.")]
    public async Task GetReportTrends_InvalidPeriod_ReturnsBadRequest()
    {
        // Arrange
        await ResetStateAsync();
        var (_, client) = await SignInViewer("reports-trends-period@test.com");
        using (client)
        {
            // Act
            var response = await client.GetAsync("/api/reports/analytics/trends?period=yearly");

            // Assert
            response.StatusCode.ShouldBe(HttpStatusCode.BadRequest);
        }
    }

    [Theory(DisplayName = "Days 1 and 365 return Ok.")]
    [InlineData(1)]
    [InlineData(365)]
    public async Task GetReportTrends_BoundaryDays_ReturnsOk(int days)
    {
        // Arrange
        await ResetStateAsync();
        var (_, client) = await SignInViewer($"reports-trends-ok-{days}@test.com");
        using (client)
        {
            // Act
            var response = await client.GetAsync($"/api/reports/analytics/trends?days={days}");

            // Assert
            response.StatusCode.ShouldBe(HttpStatusCode.OK);
        }
    }

    [Fact(DisplayName = "A mixed-case period returns Ok.")]
    public async Task GetReportTrends_MixedCasePeriod_ReturnsOk()
    {
        // Arrange
        await ResetStateAsync();
        var (_, client) = await SignInViewer("reports-trends-weekly@test.com");
        using (client)
        {
            // Act
            var response = await client.GetAsync("/api/reports/analytics/trends?period=Weekly");

            // Assert
            response.StatusCode.ShouldBe(HttpStatusCode.OK);
        }
    }

    [Fact(DisplayName = "Omitted trend query values return Ok.")]
    public async Task GetReportTrends_Defaults_ReturnsOk()
    {
        // Arrange
        await ResetStateAsync();
        var (_, client) = await SignInViewer("reports-trends-default@test.com");
        using (client)
        {
            // Act
            var response = await client.GetAsync("/api/reports/analytics/trends");

            // Assert
            response.StatusCode.ShouldBe(HttpStatusCode.OK);
        }
    }

    [Fact(DisplayName = "When reports exist, the trends list is empty.")]
    public async Task GetReportTrends_Seeded_ReturnsEmptyTrends()
    {
        // Arrange
        await ResetStateAsync();
        await SeedReport(description: "counted");
        var (_, client) = await SignInViewer("reports-trends-empty@test.com");
        using (client)
        {
            // Act
            var response = await client.GetAsync("/api/reports/analytics/trends");

            // Assert
            response.StatusCode.ShouldBe(HttpStatusCode.OK);
            (await ReadBody(response)).GetProperty("trends").GetArrayLength().ShouldBe(0);
        }
    }
}
