using System.Net;
using Shouldly;

namespace PolyBucket.Api.Tests.Features.Reports.GetTopReportedModels;

[Collection("TestCollection")]
public class GetTopReportedModelsIntegrationTests : ReportsIntegrationTest
{
    public GetTopReportedModelsIntegrationTests(global::PolyBucket.Api.Tests.TestCollectionFixture testFixture) : base(testFixture)
    {
    }

    [Fact(DisplayName = "When the request is unauthenticated, GetTopReportedModels returns Unauthorized.")]
    public async Task GetTopReportedModels_NoToken_ReturnsUnauthorized()
    {
        // Arrange
        await ResetStateAsync();
        using var client = Factory.CreateClient();

        // Act
        var response = await client.GetAsync("/api/reports/analytics/top-models");

        // Assert
        response.StatusCode.ShouldBe(HttpStatusCode.Unauthorized);
    }

    [Fact(DisplayName = "When the caller cannot view reports, GetTopReportedModels returns Forbidden.")]
    public async Task GetTopReportedModels_NoPermission_ReturnsForbidden()
    {
        // Arrange
        await ResetStateAsync();
        var (_, client) = await SignInUser("reports-top-models-user@test.com");
        using (client)
        {
            // Act
            var response = await client.GetAsync("/api/reports/analytics/top-models");

            // Assert
            response.StatusCode.ShouldBe(HttpStatusCode.Forbidden);
        }
    }

    [Theory(DisplayName = "A limit outside 1 to 100 returns BadRequest.")]
    [InlineData(0)]
    [InlineData(101)]
    public async Task GetTopReportedModels_InvalidLimit_ReturnsBadRequest(int limit)
    {
        // Arrange
        await ResetStateAsync();
        var (_, client) = await SignInViewer($"reports-top-models-bad-{limit}@test.com");
        using (client)
        {
            // Act
            var response = await client.GetAsync($"/api/reports/analytics/top-models?limit={limit}");

            // Assert
            response.StatusCode.ShouldBe(HttpStatusCode.BadRequest);
        }
    }

    [Theory(DisplayName = "Limits 1 and 100 return Ok.")]
    [InlineData(1)]
    [InlineData(100)]
    public async Task GetTopReportedModels_BoundaryLimit_ReturnsOk(int limit)
    {
        // Arrange
        await ResetStateAsync();
        var (_, client) = await SignInViewer($"reports-top-models-ok-{limit}@test.com");
        using (client)
        {
            // Act
            var response = await client.GetAsync($"/api/reports/analytics/top-models?limit={limit}");

            // Assert
            response.StatusCode.ShouldBe(HttpStatusCode.OK);
        }
    }

    [Fact(DisplayName = "When the limit is omitted, GetTopReportedModels returns Ok.")]
    public async Task GetTopReportedModels_DefaultLimit_ReturnsOk()
    {
        // Arrange
        await ResetStateAsync();
        var (_, client) = await SignInViewer("reports-top-models-default@test.com");
        using (client)
        {
            // Act
            var response = await client.GetAsync("/api/reports/analytics/top-models");

            // Assert
            response.StatusCode.ShouldBe(HttpStatusCode.OK);
        }
    }

    [Fact(DisplayName = "When reports exist, the top models list is empty.")]
    public async Task GetTopReportedModels_Seeded_ReturnsEmptyItems()
    {
        // Arrange
        await ResetStateAsync();
        await SeedReport(type: ReportType.Model, description: "model report");
        var (_, client) = await SignInViewer("reports-top-models-empty@test.com");
        using (client)
        {
            // Act
            var response = await client.GetAsync("/api/reports/analytics/top-models");

            // Assert
            response.StatusCode.ShouldBe(HttpStatusCode.OK);
            (await ReadBody(response)).GetProperty("items").GetArrayLength().ShouldBe(0);
        }
    }
}
