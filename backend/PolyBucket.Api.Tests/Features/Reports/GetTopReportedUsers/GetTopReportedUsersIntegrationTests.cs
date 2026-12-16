using System.Net;
using Shouldly;

namespace PolyBucket.Api.Tests.Features.Reports.GetTopReportedUsers;

[Collection("TestCollection")]
public class GetTopReportedUsersIntegrationTests : ReportsIntegrationTest
{
    public GetTopReportedUsersIntegrationTests(global::PolyBucket.Api.Tests.TestCollectionFixture testFixture) : base(testFixture)
    {
    }

    [Fact(DisplayName = "When the request is unauthenticated, GetTopReportedUsers returns Unauthorized.")]
    public async Task GetTopReportedUsers_NoToken_ReturnsUnauthorized()
    {
        // Arrange
        await ResetStateAsync();
        using var client = Factory.CreateClient();

        // Act
        var response = await client.GetAsync("/api/reports/analytics/top-users");

        // Assert
        response.StatusCode.ShouldBe(HttpStatusCode.Unauthorized);
    }

    [Fact(DisplayName = "When the caller cannot view reports, GetTopReportedUsers returns Forbidden.")]
    public async Task GetTopReportedUsers_NoPermission_ReturnsForbidden()
    {
        // Arrange
        await ResetStateAsync();
        var (_, client) = await SignInUser("reports-top-users-user@test.com");
        using (client)
        {
            // Act
            var response = await client.GetAsync("/api/reports/analytics/top-users");

            // Assert
            response.StatusCode.ShouldBe(HttpStatusCode.Forbidden);
        }
    }

    [Theory(DisplayName = "A limit outside 1 to 100 returns BadRequest.")]
    [InlineData(0)]
    [InlineData(101)]
    public async Task GetTopReportedUsers_InvalidLimit_ReturnsBadRequest(int limit)
    {
        // Arrange
        await ResetStateAsync();
        var (_, client) = await SignInViewer($"reports-top-users-bad-{limit}@test.com");
        using (client)
        {
            // Act
            var response = await client.GetAsync($"/api/reports/analytics/top-users?limit={limit}");

            // Assert
            response.StatusCode.ShouldBe(HttpStatusCode.BadRequest);
        }
    }

    [Theory(DisplayName = "Limits 1 and 100 return Ok.")]
    [InlineData(1)]
    [InlineData(100)]
    public async Task GetTopReportedUsers_BoundaryLimit_ReturnsOk(int limit)
    {
        // Arrange
        await ResetStateAsync();
        var (_, client) = await SignInViewer($"reports-top-users-ok-{limit}@test.com");
        using (client)
        {
            // Act
            var response = await client.GetAsync($"/api/reports/analytics/top-users?limit={limit}");

            // Assert
            response.StatusCode.ShouldBe(HttpStatusCode.OK);
        }
    }

    [Fact(DisplayName = "When the limit is omitted, GetTopReportedUsers returns Ok.")]
    public async Task GetTopReportedUsers_DefaultLimit_ReturnsOk()
    {
        // Arrange
        await ResetStateAsync();
        var (_, client) = await SignInViewer("reports-top-users-default@test.com");
        using (client)
        {
            // Act
            var response = await client.GetAsync("/api/reports/analytics/top-users");

            // Assert
            response.StatusCode.ShouldBe(HttpStatusCode.OK);
        }
    }

    [Fact(DisplayName = "When reports exist, the top users list is empty.")]
    public async Task GetTopReportedUsers_Seeded_ReturnsEmptyItems()
    {
        // Arrange
        await ResetStateAsync();
        await SeedReport(description: "user report");
        var (_, client) = await SignInViewer("reports-top-users-empty@test.com");
        using (client)
        {
            // Act
            var response = await client.GetAsync("/api/reports/analytics/top-users");

            // Assert
            response.StatusCode.ShouldBe(HttpStatusCode.OK);
            (await ReadBody(response)).GetProperty("items").GetArrayLength().ShouldBe(0);
        }
    }
}
