using System.Net;
using System.Net.Http.Json;
using Microsoft.EntityFrameworkCore;
using Shouldly;

namespace PolyBucket.Api.Tests.Features.Reports.SubmitReport;

[Collection("TestCollection")]
public class SubmitReportIntegrationTests : ReportsIntegrationTest
{
    public SubmitReportIntegrationTests(global::PolyBucket.Api.Tests.TestCollectionFixture testFixture) : base(testFixture)
    {
    }

    [Fact(DisplayName = "When the request is unauthenticated, SubmitReport returns Unauthorized.")]
    public async Task SubmitReport_NoToken_ReturnsUnauthorized()
    {
        // Arrange
        await ResetStateAsync();
        using var client = Factory.CreateClient();

        // Act
        var response = await client.PostAsJsonAsync("/api/reports", Body(Guid.NewGuid(), "Model", "Spam", "spam"));

        // Assert
        response.StatusCode.ShouldBe(HttpStatusCode.Unauthorized);
    }

    [Fact(DisplayName = "When a signed-in user submits a report, the row stores that user and stays unresolved.")]
    public async Task SubmitReport_Valid_StoresUnresolvedReport()
    {
        // Arrange
        await ResetStateAsync();
        await SetReporting(true, true);
        var (reporter, client) = await SignInUser("reports-submit@test.com");
        var targetId = Guid.NewGuid();
        using (client)
        {
            // Act
            var response = await client.PostAsJsonAsync("/api/reports", Body(targetId, "Model", "Spam", "spam links"));

            // Assert
            response.StatusCode.ShouldBe(HttpStatusCode.OK);
        }

        var stored = await DbContext.Reports.AsNoTracking().SingleAsync();
        stored.ReporterId.ShouldBe(reporter.Id);
        stored.TargetId.ShouldBe(targetId);
        stored.Type.ShouldBe(ReportType.Model);
        stored.Reason.ShouldBe(ReportReason.Spam);
        stored.IsResolved.ShouldBeFalse();
        stored.Resolution.ShouldBe(string.Empty);
    }

    [Fact(DisplayName = "When the caller reports a model and a comment, both types are stored.")]
    public async Task SubmitReport_ModelAndComment_StoresBoth()
    {
        // Arrange
        await ResetStateAsync();
        await SetReporting(true, true);
        var (_, client) = await SignInUser("reports-types@test.com");
        using (client)
        {
            // Act
            var modelResponse = await client.PostAsJsonAsync("/api/reports", Body(Guid.NewGuid(), "Model", "Copyright", "copied file"));
            var commentResponse = await client.PostAsJsonAsync("/api/reports", Body(Guid.NewGuid(), "Comment", "Inappropriate", "abuse"));

            // Assert
            modelResponse.StatusCode.ShouldBe(HttpStatusCode.OK);
            commentResponse.StatusCode.ShouldBe(HttpStatusCode.OK);
        }

        DbContext.ChangeTracker.Clear();
        var types = await DbContext.Reports.AsNoTracking().Select(report => report.Type).ToListAsync();
        types.ShouldBe(new[] { ReportType.Model, ReportType.Comment }, ignoreOrder: true);
    }

    [Fact(DisplayName = "When the same target is reported twice, both rows are stored.")]
    public async Task SubmitReport_SameTargetTwice_StoresBoth()
    {
        // Arrange
        await ResetStateAsync();
        await SetReporting(true, true);
        var (_, client) = await SignInUser("reports-dup@test.com");
        var targetId = Guid.NewGuid();
        using (client)
        {
            // Act
            var first = await client.PostAsJsonAsync("/api/reports", Body(targetId, "Model", "Spam", "first"));
            var second = await client.PostAsJsonAsync("/api/reports", Body(targetId, "Model", "Other", "second"));

            // Assert
            first.StatusCode.ShouldBe(HttpStatusCode.OK);
            second.StatusCode.ShouldBe(HttpStatusCode.OK);
        }

        (await CountReportsAsync()).ShouldBe(2);
    }

    [Fact(DisplayName = "When reporting is disabled, SubmitReport returns Forbidden and stores nothing.")]
    public async Task SubmitReport_Disabled_ReturnsForbidden()
    {
        // Arrange
        await ResetStateAsync();
        await SetReporting(false, true);
        var (_, client) = await SignInUser("reports-off@test.com");
        using (client)
        {
            // Act
            var response = await client.PostAsJsonAsync("/api/reports", Body(Guid.NewGuid(), "Model", "Spam", "spam"));

            // Assert
            response.StatusCode.ShouldBe(HttpStatusCode.Forbidden);
        }

        (await CountReportsAsync()).ShouldBe(0);
    }

    [Fact(DisplayName = "When details are required and the description is whitespace, SubmitReport returns BadRequest.")]
    public async Task SubmitReport_WhitespaceDescription_ReturnsBadRequest()
    {
        // Arrange
        await ResetStateAsync();
        await SetReporting(true, true);
        var (_, client) = await SignInUser("reports-blank@test.com");
        using (client)
        {
            // Act
            var response = await client.PostAsJsonAsync("/api/reports", Body(Guid.NewGuid(), "Model", "Spam", "   "));

            // Assert
            response.StatusCode.ShouldBe(HttpStatusCode.BadRequest);
        }

        (await CountReportsAsync()).ShouldBe(0);
    }

    [Fact(DisplayName = "When details are not required, an empty description is stored.")]
    public async Task SubmitReport_EmptyDescriptionAllowed_ReturnsOk()
    {
        // Arrange
        await ResetStateAsync();
        await SetReporting(true, false);
        var (_, client) = await SignInUser("reports-empty@test.com");
        using (client)
        {
            // Act
            var response = await client.PostAsJsonAsync("/api/reports", Body(Guid.NewGuid(), "Comment", "Other", ""));

            // Assert
            response.StatusCode.ShouldBe(HttpStatusCode.OK);
        }

        DbContext.ChangeTracker.Clear();
        var stored = await DbContext.Reports.AsNoTracking().SingleAsync();
        stored.Description.ShouldBe(string.Empty);
    }

    [Fact(DisplayName = "When the description property is missing, SubmitReport returns BadRequest.")]
    public async Task SubmitReport_MissingDescription_ReturnsBadRequest()
    {
        // Arrange
        await ResetStateAsync();
        await SetReporting(true, false);
        var (_, client) = await SignInUser("reports-missing-body@test.com");
        var payload = new Dictionary<string, object?>
        {
            ["type"] = "Model",
            ["targetId"] = Guid.NewGuid(),
            ["reason"] = "Spam"
        };
        using (client)
        {
            // Act
            var response = await client.PostAsJsonAsync("/api/reports", payload);

            // Assert
            response.StatusCode.ShouldBe(HttpStatusCode.BadRequest);
        }

        (await CountReportsAsync()).ShouldBe(0);
    }

    [Fact(DisplayName = "When the type value is unknown, SubmitReport returns BadRequest.")]
    public async Task SubmitReport_UnknownType_ReturnsBadRequest()
    {
        // Arrange
        await ResetStateAsync();
        var (_, client) = await SignInUser("reports-bad-type@test.com");
        using (client)
        {
            // Act
            var response = await client.PostAsJsonAsync("/api/reports", Body(Guid.NewGuid(), "Nope", "Spam", "spam"));

            // Assert
            response.StatusCode.ShouldBe(HttpStatusCode.BadRequest);
        }
    }

    [Fact(DisplayName = "When the reason value is unknown, SubmitReport returns BadRequest.")]
    public async Task SubmitReport_UnknownReason_ReturnsBadRequest()
    {
        // Arrange
        await ResetStateAsync();
        var (_, client) = await SignInUser("reports-bad-reason@test.com");
        using (client)
        {
            // Act
            var response = await client.PostAsJsonAsync("/api/reports", Body(Guid.NewGuid(), "Model", "Nope", "spam"));

            // Assert
            response.StatusCode.ShouldBe(HttpStatusCode.BadRequest);
        }
    }

    private static object Body(Guid targetId, string type, string reason, string description) =>
        new { type, targetId, reason, description };
}
