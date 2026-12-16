using System.Net;
using Shouldly;

namespace PolyBucket.Api.Tests.Features.Reports.GetReportsForTarget;

[Collection("TestCollection")]
public class GetReportsForTargetIntegrationTests : ReportsIntegrationTest
{
    public GetReportsForTargetIntegrationTests(global::PolyBucket.Api.Tests.TestCollectionFixture testFixture) : base(testFixture)
    {
    }

    [Fact(DisplayName = "When the request is unauthenticated, GetReportsForTarget returns Unauthorized.")]
    public async Task GetReportsForTarget_NoToken_ReturnsUnauthorized()
    {
        // Arrange
        await ResetStateAsync();
        using var client = Factory.CreateClient();

        // Act
        var response = await client.GetAsync($"/api/reports/target/{Guid.NewGuid()}?type=Model");

        // Assert
        response.StatusCode.ShouldBe(HttpStatusCode.Unauthorized);
    }

    [Fact(DisplayName = "When the caller cannot view reports, GetReportsForTarget returns Forbidden.")]
    public async Task GetReportsForTarget_NoPermission_ReturnsForbidden()
    {
        // Arrange
        await ResetStateAsync();
        var (_, client) = await SignInUser("reports-target-user@test.com");
        using (client)
        {
            // Act
            var response = await client.GetAsync($"/api/reports/target/{Guid.NewGuid()}?type=Model");

            // Assert
            response.StatusCode.ShouldBe(HttpStatusCode.Forbidden);
        }
    }

    [Fact(DisplayName = "When the type query is missing, GetReportsForTarget returns BadRequest.")]
    public async Task GetReportsForTarget_MissingType_ReturnsBadRequest()
    {
        // Arrange
        await ResetStateAsync();
        var (_, client) = await SignInViewer("reports-target-missing@test.com");
        using (client)
        {
            // Act
            var response = await client.GetAsync($"/api/reports/target/{Guid.NewGuid()}");

            // Assert
            response.StatusCode.ShouldBe(HttpStatusCode.BadRequest);
        }
    }

    [Fact(DisplayName = "When the type value is unknown, GetReportsForTarget returns BadRequest.")]
    public async Task GetReportsForTarget_UnknownType_ReturnsBadRequest()
    {
        // Arrange
        await ResetStateAsync();
        var (_, client) = await SignInViewer("reports-target-bad@test.com");
        using (client)
        {
            // Act
            var response = await client.GetAsync($"/api/reports/target/{Guid.NewGuid()}?type=Nope");

            // Assert
            response.StatusCode.ShouldBe(HttpStatusCode.BadRequest);
        }
    }

    [Fact(DisplayName = "GetReportsForTarget returns only the matching type and target, newest first.")]
    public async Task GetReportsForTarget_Match_FiltersAndOrders()
    {
        // Arrange
        await ResetStateAsync();
        var targetId = Guid.NewGuid();
        var older = await SeedReport(type: ReportType.Comment, targetId: targetId, createdAt: new DateTime(2024, 1, 1, 0, 0, 0, DateTimeKind.Utc), description: "older");
        var newer = await SeedReport(type: ReportType.Comment, targetId: targetId, createdAt: new DateTime(2024, 6, 1, 0, 0, 0, DateTimeKind.Utc), description: "newer");
        await SeedReport(type: ReportType.Model, targetId: targetId, description: "same target other type");
        await SeedReport(type: ReportType.Comment, targetId: Guid.NewGuid(), description: "other target");
        var (_, client) = await SignInViewer("reports-target-match@test.com");
        using (client)
        {
            // Act
            var response = await client.GetAsync($"/api/reports/target/{targetId}?type=Comment");

            // Assert
            response.StatusCode.ShouldBe(HttpStatusCode.OK);
            var reports = await ReadBody(response);
            reports.GetArrayLength().ShouldBe(2);
            reports[0].GetProperty("id").GetGuid().ShouldBe(newer.Id);
            reports[1].GetProperty("id").GetGuid().ShouldBe(older.Id);
        }
    }

    [Fact(DisplayName = "When the target has no reports, GetReportsForTarget returns an empty list.")]
    public async Task GetReportsForTarget_UnknownTarget_ReturnsEmpty()
    {
        // Arrange
        await ResetStateAsync();
        await SeedReport(type: ReportType.Model, description: "other");
        var (_, client) = await SignInViewer("reports-target-empty@test.com");
        using (client)
        {
            // Act
            var response = await client.GetAsync($"/api/reports/target/{Guid.NewGuid()}?type=Model");

            // Assert
            response.StatusCode.ShouldBe(HttpStatusCode.OK);
            (await ReadBody(response)).GetArrayLength().ShouldBe(0);
        }
    }
}
