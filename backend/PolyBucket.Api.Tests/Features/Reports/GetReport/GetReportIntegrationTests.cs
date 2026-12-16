using System.Net;
using Shouldly;

namespace PolyBucket.Api.Tests.Features.Reports.GetReport;

[Collection("TestCollection")]
public class GetReportIntegrationTests : ReportsIntegrationTest
{
    public GetReportIntegrationTests(global::PolyBucket.Api.Tests.TestCollectionFixture testFixture) : base(testFixture)
    {
    }

    [Fact(DisplayName = "When the request is unauthenticated, GetReport returns Unauthorized.")]
    public async Task GetReport_NoToken_ReturnsUnauthorized()
    {
        // Arrange
        await ResetStateAsync();
        using var client = Factory.CreateClient();

        // Act
        var response = await client.GetAsync($"/api/reports/{Guid.NewGuid()}");

        // Assert
        response.StatusCode.ShouldBe(HttpStatusCode.Unauthorized);
    }

    [Fact(DisplayName = "When the caller cannot view reports, GetReport returns Forbidden.")]
    public async Task GetReport_NoPermission_ReturnsForbidden()
    {
        // Arrange
        await ResetStateAsync();
        var report = await SeedReport();
        var (_, client) = await SignInUser("reports-get-user@test.com");
        using (client)
        {
            // Act
            var response = await client.GetAsync($"/api/reports/{report.Id}");

            // Assert
            response.StatusCode.ShouldBe(HttpStatusCode.Forbidden);
        }
    }

    [Fact(DisplayName = "When the report exists, GetReport returns it, including a resolved report.")]
    public async Task GetReport_Found_ReturnsReport()
    {
        // Arrange
        await ResetStateAsync();
        var open = await SeedReport(description: "open");
        var resolved = await SeedReport(description: "closed", isResolved: true, resolution: "removed");
        var (_, client) = await SignInViewer("reports-get-view@test.com");
        using (client)
        {
            // Act
            var openResponse = await client.GetAsync($"/api/reports/{open.Id}");
            var resolvedResponse = await client.GetAsync($"/api/reports/{resolved.Id}");

            // Assert
            openResponse.StatusCode.ShouldBe(HttpStatusCode.OK);
            resolvedResponse.StatusCode.ShouldBe(HttpStatusCode.OK);
            (await ReadBody(openResponse)).GetProperty("isResolved").GetBoolean().ShouldBeFalse();
            var resolvedBody = await ReadBody(resolvedResponse);
            resolvedBody.GetProperty("id").GetGuid().ShouldBe(resolved.Id);
            resolvedBody.GetProperty("isResolved").GetBoolean().ShouldBeTrue();
            resolvedBody.GetProperty("resolution").GetString().ShouldBe("removed");
        }
    }

    [Fact(DisplayName = "When the report id is unknown, GetReport returns NotFound.")]
    public async Task GetReport_Unknown_ReturnsNotFound()
    {
        // Arrange
        await ResetStateAsync();
        var (_, client) = await SignInViewer("reports-get-missing@test.com");
        using (client)
        {
            // Act
            var response = await client.GetAsync($"/api/reports/{Guid.NewGuid()}");

            // Assert
            response.StatusCode.ShouldBe(HttpStatusCode.NotFound);
        }
    }
}
