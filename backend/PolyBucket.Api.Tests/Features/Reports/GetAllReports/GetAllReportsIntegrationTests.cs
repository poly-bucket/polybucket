using System.Net;
using System.Text.Json;
using Shouldly;

namespace PolyBucket.Api.Tests.Features.Reports.GetAllReports;

[Collection("TestCollection")]
public class GetAllReportsIntegrationTests : ReportsIntegrationTest
{
    public GetAllReportsIntegrationTests(global::PolyBucket.Api.Tests.TestCollectionFixture testFixture) : base(testFixture)
    {
    }

    [Fact(DisplayName = "When the request is unauthenticated, GetAllReports returns Unauthorized.")]
    public async Task GetAllReports_NoToken_ReturnsUnauthorized()
    {
        // Arrange
        await ResetStateAsync();
        using var client = Factory.CreateClient();

        // Act
        var response = await client.GetAsync("/api/reports");

        // Assert
        response.StatusCode.ShouldBe(HttpStatusCode.Unauthorized);
    }

    [Fact(DisplayName = "When the caller cannot view reports, GetAllReports returns Forbidden.")]
    public async Task GetAllReports_NoPermission_ReturnsForbidden()
    {
        // Arrange
        await ResetStateAsync();
        var (_, client) = await SignInUser("reports-list-user@test.com");
        using (client)
        {
            // Act
            var response = await client.GetAsync("/api/reports");

            // Assert
            response.StatusCode.ShouldBe(HttpStatusCode.Forbidden);
        }
    }

    [Theory(DisplayName = "Invalid pagination returns BadRequest.")]
    [InlineData(0, 20)]
    [InlineData(1, 0)]
    [InlineData(1, 101)]
    public async Task GetAllReports_InvalidPaging_ReturnsBadRequest(int page, int pageSize)
    {
        // Arrange
        await ResetStateAsync();
        var (_, client) = await SignInViewer($"reports-list-page-{page}-{pageSize}@test.com");
        using (client)
        {
            // Act
            var response = await client.GetAsync($"/api/reports?page={page}&pageSize={pageSize}");

            // Assert
            response.StatusCode.ShouldBe(HttpStatusCode.BadRequest);
        }
    }

    [Theory(DisplayName = "Page sizes 1 and 100 return Ok.")]
    [InlineData(1)]
    [InlineData(100)]
    public async Task GetAllReports_BoundaryPageSize_ReturnsOk(int pageSize)
    {
        // Arrange
        await ResetStateAsync();
        await SeedReport(description: "one");
        var (_, client) = await SignInViewer($"reports-list-size-{pageSize}@test.com");
        using (client)
        {
            // Act
            var response = await client.GetAsync($"/api/reports?page=1&pageSize={pageSize}");

            // Assert
            response.StatusCode.ShouldBe(HttpStatusCode.OK);
            var body = await ReadBody(response);
            body.GetProperty("pageSize").GetInt32().ShouldBe(pageSize);
            body.GetProperty("reports").GetArrayLength().ShouldBe(1);
        }
    }

    [Fact(DisplayName = "GetAllReports returns the newest report first.")]
    public async Task GetAllReports_Order_NewestFirst()
    {
        // Arrange
        await ResetStateAsync();
        var older = await SeedReport(createdAt: new DateTime(2024, 1, 1, 0, 0, 0, DateTimeKind.Utc), description: "older");
        var newer = await SeedReport(createdAt: new DateTime(2024, 6, 1, 0, 0, 0, DateTimeKind.Utc), description: "newer");
        var (_, client) = await SignInViewer("reports-list-order@test.com");
        using (client)
        {
            // Act
            var response = await client.GetAsync("/api/reports");

            // Assert
            response.StatusCode.ShouldBe(HttpStatusCode.OK);
            var reports = (await ReadBody(response)).GetProperty("reports");
            reports[0].GetProperty("id").GetGuid().ShouldBe(newer.Id);
            reports[1].GetProperty("id").GetGuid().ShouldBe(older.Id);
        }
    }

    [Fact(DisplayName = "The unresolved filter omits resolved reports.")]
    public async Task GetAllReports_UnresolvedFilter_OmitsResolved()
    {
        // Arrange
        await ResetStateAsync();
        var open = await SeedReport(description: "open");
        await SeedReport(description: "closed", isResolved: true, resolution: "done");
        var (_, client) = await SignInViewer("reports-list-open@test.com");
        using (client)
        {
            // Act
            var response = await client.GetAsync("/api/reports?isResolved=false");

            // Assert
            response.StatusCode.ShouldBe(HttpStatusCode.OK);
            var body = await ReadBody(response);
            body.GetProperty("totalCount").GetInt32().ShouldBe(1);
            Ids(body).ShouldBe(new[] { open.Id });
        }
    }

    [Fact(DisplayName = "The type filter omits other report types.")]
    public async Task GetAllReports_TypeFilter_OmitsOtherTypes()
    {
        // Arrange
        await ResetStateAsync();
        await SeedReport(type: ReportType.Model, description: "model");
        var comment = await SeedReport(type: ReportType.Comment, description: "comment");
        var (_, client) = await SignInViewer("reports-list-type@test.com");
        using (client)
        {
            // Act
            var response = await client.GetAsync("/api/reports?type=Comment");

            // Assert
            response.StatusCode.ShouldBe(HttpStatusCode.OK);
            Ids(await ReadBody(response)).ShouldBe(new[] { comment.Id });
        }
    }

    [Fact(DisplayName = "Resolution and type filters apply together.")]
    public async Task GetAllReports_BothFilters_ApplyTogether()
    {
        // Arrange
        await ResetStateAsync();
        await SeedReport(type: ReportType.Model, description: "model-open");
        var keep = await SeedReport(type: ReportType.Comment, description: "comment-open");
        await SeedReport(type: ReportType.Comment, description: "comment-closed", isResolved: true, resolution: "done");
        await SeedReport(type: ReportType.Model, description: "model-closed", isResolved: true, resolution: "done");
        var (_, client) = await SignInViewer("reports-list-both@test.com");
        using (client)
        {
            // Act
            var response = await client.GetAsync("/api/reports?isResolved=false&type=Comment");

            // Assert
            response.StatusCode.ShouldBe(HttpStatusCode.OK);
            var body = await ReadBody(response);
            body.GetProperty("totalCount").GetInt32().ShouldBe(1);
            Ids(body).ShouldBe(new[] { keep.Id });
        }
    }

    [Fact(DisplayName = "Page 2 returns the older report and the filtered totals.")]
    public async Task GetAllReports_SecondPage_ReturnsOlderReport()
    {
        // Arrange
        await ResetStateAsync();
        var older = await SeedReport(createdAt: new DateTime(2024, 1, 1, 0, 0, 0, DateTimeKind.Utc), description: "older");
        await SeedReport(createdAt: new DateTime(2024, 6, 1, 0, 0, 0, DateTimeKind.Utc), description: "newer");
        var (_, client) = await SignInViewer("reports-list-page2@test.com");
        using (client)
        {
            // Act
            var response = await client.GetAsync("/api/reports?page=2&pageSize=1");

            // Assert
            response.StatusCode.ShouldBe(HttpStatusCode.OK);
            var body = await ReadBody(response);
            body.GetProperty("totalCount").GetInt32().ShouldBe(2);
            body.GetProperty("totalPages").GetInt32().ShouldBe(2);
            Ids(body).ShouldBe(new[] { older.Id });
        }
    }

    [Fact(DisplayName = "A page past the end returns an empty list and the same total.")]
    public async Task GetAllReports_PastEnd_ReturnsEmptyPage()
    {
        // Arrange
        await ResetStateAsync();
        await SeedReport(description: "one");
        await SeedReport(description: "two");
        var (_, client) = await SignInViewer("reports-list-past@test.com");
        using (client)
        {
            // Act
            var response = await client.GetAsync("/api/reports?page=3&pageSize=1");

            // Assert
            response.StatusCode.ShouldBe(HttpStatusCode.OK);
            var body = await ReadBody(response);
            body.GetProperty("reports").GetArrayLength().ShouldBe(0);
            body.GetProperty("totalCount").GetInt32().ShouldBe(2);
            body.GetProperty("totalPages").GetInt32().ShouldBe(2);
        }
    }

    private static Guid[] Ids(JsonElement body) =>
        body.GetProperty("reports").EnumerateArray().Select(item => item.GetProperty("id").GetGuid()).ToArray();
}
