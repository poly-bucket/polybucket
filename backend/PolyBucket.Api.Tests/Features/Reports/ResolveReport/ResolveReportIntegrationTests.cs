using System.Net;
using System.Net.Http.Json;
using Shouldly;

namespace PolyBucket.Api.Tests.Features.Reports.ResolveReport;

[Collection("TestCollection")]
public class ResolveReportIntegrationTests : ReportsIntegrationTest
{
    public ResolveReportIntegrationTests(global::PolyBucket.Api.Tests.TestCollectionFixture testFixture) : base(testFixture)
    {
    }

    [Fact(DisplayName = "When the request is unauthenticated, ResolveReport returns Unauthorized.")]
    public async Task ResolveReport_NoToken_ReturnsUnauthorized()
    {
        // Arrange
        await ResetStateAsync();
        using var client = Factory.CreateClient();

        // Act
        var response = await client.PostAsJsonAsync($"/api/reports/{Guid.NewGuid()}/resolve", new { resolution = "closed" });

        // Assert
        response.StatusCode.ShouldBe(HttpStatusCode.Unauthorized);
    }

    [Fact(DisplayName = "When the caller has no handle permission, ResolveReport returns Forbidden.")]
    public async Task ResolveReport_NoPermission_ReturnsForbidden()
    {
        // Arrange
        await ResetStateAsync();
        var report = await SeedReport();
        var (_, client) = await SignInUser("reports-resolve-user@test.com");
        using (client)
        {
            // Act
            var response = await client.PostAsJsonAsync($"/api/reports/{report.Id}/resolve", new { resolution = "closed" });

            // Assert
            response.StatusCode.ShouldBe(HttpStatusCode.Forbidden);
        }

        var stored = await FindReportAsync(report.Id);
        stored.ShouldNotBeNull();
        stored.IsResolved.ShouldBeFalse();
    }

    [Fact(DisplayName = "When the caller can only view reports, ResolveReport returns Forbidden.")]
    public async Task ResolveReport_ViewOnly_ReturnsForbidden()
    {
        // Arrange
        await ResetStateAsync();
        var report = await SeedReport();
        var (_, client) = await SignInViewer("reports-resolve-view@test.com");
        using (client)
        {
            // Act
            var response = await client.PostAsJsonAsync($"/api/reports/{report.Id}/resolve", new { resolution = "closed" });

            // Assert
            response.StatusCode.ShouldBe(HttpStatusCode.Forbidden);
        }

        var stored = await FindReportAsync(report.Id);
        stored.ShouldNotBeNull();
        stored.IsResolved.ShouldBeFalse();
    }

    [Fact(DisplayName = "When the caller can handle reports, the row stores the resolution and the resolver.")]
    public async Task ResolveReport_Handler_StoresResolution()
    {
        // Arrange
        await ResetStateAsync();
        var report = await SeedReport();
        var (handler, client) = await SignInHandler("reports-resolve-ok@test.com");
        using (client)
        {
            // Act
            var response = await client.PostAsJsonAsync($"/api/reports/{report.Id}/resolve", new { resolution = "removed" });

            // Assert
            response.StatusCode.ShouldBe(HttpStatusCode.OK);
        }

        var stored = await FindReportAsync(report.Id);
        stored.ShouldNotBeNull();
        stored.IsResolved.ShouldBeTrue();
        stored.Resolution.ShouldBe("removed");
        stored.ResolvedById.ShouldBe(handler.Id);
        stored.ResolvedAt.ShouldNotBeNull();
    }

    [Fact(DisplayName = "When the report id is unknown, ResolveReport returns Ok and adds no row.")]
    public async Task ResolveReport_Unknown_ReturnsOk()
    {
        // Arrange
        await ResetStateAsync();
        var (_, client) = await SignInHandler("reports-resolve-missing@test.com");
        using (client)
        {
            // Act
            var response = await client.PostAsJsonAsync($"/api/reports/{Guid.NewGuid()}/resolve", new { resolution = "closed" });

            // Assert
            response.StatusCode.ShouldBe(HttpStatusCode.OK);
        }

        (await CountReportsAsync()).ShouldBe(0);
    }

    [Fact(DisplayName = "When a report is resolved twice, the later resolution replaces the first.")]
    public async Task ResolveReport_Twice_ReplacesResolution()
    {
        // Arrange
        await ResetStateAsync();
        var report = await SeedReport();
        var (firstHandler, firstClient) = await SignInHandler("reports-resolve-first@test.com");
        using (firstClient)
        {
            var first = await firstClient.PostAsJsonAsync($"/api/reports/{report.Id}/resolve", new { resolution = "first" });
            first.StatusCode.ShouldBe(HttpStatusCode.OK);
        }

        var (secondHandler, secondClient) = await SignInHandler("reports-resolve-second@test.com");
        using (secondClient)
        {
            // Act
            var second = await secondClient.PostAsJsonAsync($"/api/reports/{report.Id}/resolve", new { resolution = "second" });

            // Assert
            second.StatusCode.ShouldBe(HttpStatusCode.OK);
        }

        var stored = await FindReportAsync(report.Id);
        stored.ShouldNotBeNull();
        stored.Resolution.ShouldBe("second");
        stored.ResolvedById.ShouldBe(secondHandler.Id);
        stored.ResolvedById.ShouldNotBe(firstHandler.Id);
    }

    [Fact(DisplayName = "When the resolution text is empty, ResolveReport stores the empty string.")]
    public async Task ResolveReport_EmptyResolution_StoresEmptyString()
    {
        // Arrange
        await ResetStateAsync();
        var report = await SeedReport();
        var (_, client) = await SignInHandler("reports-resolve-empty@test.com");
        using (client)
        {
            // Act
            var response = await client.PostAsJsonAsync($"/api/reports/{report.Id}/resolve", new { resolution = "" });

            // Assert
            response.StatusCode.ShouldBe(HttpStatusCode.OK);
        }

        var stored = await FindReportAsync(report.Id);
        stored.ShouldNotBeNull();
        stored.IsResolved.ShouldBeTrue();
        stored.Resolution.ShouldBe(string.Empty);
    }
}
