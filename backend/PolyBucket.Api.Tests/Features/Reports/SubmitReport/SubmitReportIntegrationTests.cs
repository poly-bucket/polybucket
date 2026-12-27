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

    [Fact(DisplayName = "When the same reporter submits a duplicate unresolved report for the same target, SubmitReport returns Conflict.")]
    public async Task SubmitReport_SameTargetTwiceWhileUnresolved_ReturnsConflict()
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
            second.StatusCode.ShouldBe(HttpStatusCode.Conflict);
        }

        (await CountReportsAsync()).ShouldBe(1);
    }

    [Fact(DisplayName = "When a prior report is resolved, the same reporter may submit a new report for that target.")]
    public async Task SubmitReport_AfterPreviousResolved_AllowsNewReport()
    {
        // Arrange
        await ResetStateAsync();
        await SetReporting(true, true);
        var (reporter, client) = await SignInUser("reports-resolved@test.com");
        var targetId = Guid.NewGuid();
        await SeedReport(type: ReportType.Model, targetId: targetId, reporterId: reporter.Id, isResolved: true, resolution: "Closed");
        using (client)
        {
            // Act
            var response = await client.PostAsJsonAsync("/api/reports", Body(targetId, "Model", "Spam", "recurrence"));

            // Assert
            response.StatusCode.ShouldBe(HttpStatusCode.OK);
        }

        (await CountReportsAsync()).ShouldBe(2);
    }

    [Fact(DisplayName = "When a second user reports the same target, both reports are stored.")]
    public async Task SubmitReport_DifferentReportersSameTarget_StoresBoth()
    {
        // Arrange
        await ResetStateAsync();
        await SetReporting(true, true);
        var (_, firstClient) = await SignInUser("reports-first@test.com");
        var (_, secondClient) = await SignInUser("reports-second@test.com");
        var targetId = Guid.NewGuid();
        using (firstClient)
        using (secondClient)
        {
            // Act
            var first = await firstClient.PostAsJsonAsync("/api/reports", Body(targetId, "Model", "Spam", "first user"));
            var second = await secondClient.PostAsJsonAsync("/api/reports", Body(targetId, "Model", "Spam", "second user"));

            // Assert
            first.StatusCode.ShouldBe(HttpStatusCode.OK);
            second.StatusCode.ShouldBe(HttpStatusCode.OK);
        }

        (await CountReportsAsync()).ShouldBe(2);
    }

    [Fact(DisplayName = "When the caller reports their own model, SubmitReport returns BadRequest and stores nothing.")]
    public async Task SubmitReport_OwnModel_ReturnsBadRequest()
    {
        // Arrange
        await ResetStateAsync();
        await SetReporting(true, true);
        var (author, client) = await SignInUser("reports-self-model@test.com");
        var model = await ModelFactory.CreateTestModel(author.Id);
        using (client)
        {
            // Act
            var response = await client.PostAsJsonAsync("/api/reports", Body(model.Id, "Model", "Spam", "my own model"));

            // Assert
            response.StatusCode.ShouldBe(HttpStatusCode.BadRequest);
        }

        (await CountReportsAsync()).ShouldBe(0);
    }

    [Fact(DisplayName = "When the caller reports their own comment, SubmitReport returns BadRequest and stores nothing.")]
    public async Task SubmitReport_OwnComment_ReturnsBadRequest()
    {
        // Arrange
        await ResetStateAsync();
        await SetReporting(true, true);
        var (author, client) = await SignInUser("reports-self-comment@test.com");
        var now = DateTime.UtcNow;
        var comment = new PolyBucket.Database.Entities.Comments.EnhancedComment
        {
            Id = Guid.NewGuid(),
            Content = "My own comment",
            TargetId = Guid.NewGuid(),
            TargetType = PolyBucket.Database.Entities.Comments.CommentTargetType.Model,
            AuthorId = author.Id,
            CreatedAt = now,
            CreatedById = author.Id,
            UpdatedAt = now,
            UpdatedById = author.Id
        };
        DbContext.EnhancedComments.Add(comment);
        await DbContext.SaveChangesAsync();
        using (client)
        {
            // Act
            var response = await client.PostAsJsonAsync("/api/reports", Body(comment.Id, "Comment", "Other", "my own comment"));

            // Assert
            response.StatusCode.ShouldBe(HttpStatusCode.BadRequest);
        }

        (await CountReportsAsync()).ShouldBe(0);
    }

    [Fact(DisplayName = "When report submissions exceed the rate limit, SubmitReport returns 429 with Retry-After.")]
    public async Task SubmitReport_ExceedingRateLimit_Returns429()
    {
        // Arrange
        await ResetStateAsync();
        await SetReporting(true, true);
        var user = await CreateTestUser("reports-ratelimit@test.com", Password);

        Environment.SetEnvironmentVariable("POLYBUCKET_FORCE_RATE_LIMIT", "true");
        Environment.SetEnvironmentVariable("RateLimiting__Enabled", "true");
        Environment.SetEnvironmentVariable("RateLimiting__ReportSubmission__PermitLimit", "2");
        Environment.SetEnvironmentVariable("RateLimiting__ReportSubmission__WindowSeconds", "60");
        try
        {
            await using var limitedFactory = Factory.WithWebHostBuilder(_ => { });
            using var client = limitedFactory.CreateClient();
            var token = await GetAuthTokenWithClient(client, user.Email, Password);
            client.DefaultRequestHeaders.Authorization = new System.Net.Http.Headers.AuthenticationHeaderValue("Bearer", token);

            // Act
            var first = await client.PostAsJsonAsync("/api/reports", Body(Guid.NewGuid(), "Model", "Spam", "one"));
            var second = await client.PostAsJsonAsync("/api/reports", Body(Guid.NewGuid(), "Model", "Spam", "two"));
            var third = await client.PostAsJsonAsync("/api/reports", Body(Guid.NewGuid(), "Model", "Spam", "three"));

            // Assert
            first.StatusCode.ShouldBe(HttpStatusCode.OK);
            second.StatusCode.ShouldBe(HttpStatusCode.OK);
            third.StatusCode.ShouldBe(HttpStatusCode.TooManyRequests);
            third.Headers.Contains("Retry-After").ShouldBeTrue();
        }
        finally
        {
            Environment.SetEnvironmentVariable("POLYBUCKET_FORCE_RATE_LIMIT", null);
            Environment.SetEnvironmentVariable("RateLimiting__Enabled", null);
            Environment.SetEnvironmentVariable("RateLimiting__ReportSubmission__PermitLimit", null);
            Environment.SetEnvironmentVariable("RateLimiting__ReportSubmission__WindowSeconds", null);
        }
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
