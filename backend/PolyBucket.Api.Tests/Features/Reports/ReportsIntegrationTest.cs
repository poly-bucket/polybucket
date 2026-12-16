using System.Net.Http.Headers;
using System.Text.Json;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using PolyBucket.Api.Features.ACL.Domain;
using PolyBucket.Api.Features.SystemSettings.Services;
using PolyBucket.Api.Tests.Features.ACL;

namespace PolyBucket.Api.Tests.Features.Reports;

public abstract class ReportsIntegrationTest : global::PolyBucket.Api.Tests.BaseIntegrationTest
{
    protected const string Password = "TestPassword123!";

    protected ReportsIntegrationTest(global::PolyBucket.Api.Tests.TestCollectionFixture testFixture) : base(testFixture)
    {
    }

    protected override async Task ResetStateAsync()
    {
        await base.ResetStateAsync();
        ServiceScope.ServiceProvider.GetRequiredService<ISiteModelAdvancedPolicy>().Invalidate();
    }

    protected async Task<HttpClient> AuthorizedClient(string email)
    {
        var client = Factory.CreateClient();
        var token = await GetAuthTokenWithClient(client, email, Password);
        client.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue("Bearer", token);
        return client;
    }

    protected async Task<(User User, HttpClient Client)> SignInUser(string email)
    {
        var user = await CreateTestUser(email, Password);
        return (user, await AuthorizedClient(email));
    }

    protected async Task<(User User, HttpClient Client)> SignInWithPermissions(string email, params string[] permissions)
    {
        var user = await CreateTestUser(email, Password);
        var role = await AclIntegrationUsers.AddRole(DbContext, $"rpt-{Guid.NewGuid():N}"[..16], priority: 400);
        foreach (var permission in permissions)
        {
            await AclIntegrationUsers.Grant(DbContext, role.Id, permission);
        }

        await AclIntegrationUsers.SetPrimaryRole(DbContext, user.Id, role.Id);
        return (user, await AuthorizedClient(email));
    }

    protected Task<(User User, HttpClient Client)> SignInViewer(string email) =>
        SignInWithPermissions(email, PermissionConstants.MODERATION_VIEW_REPORTS);

    protected Task<(User User, HttpClient Client)> SignInHandler(string email) =>
        SignInWithPermissions(email, PermissionConstants.MODERATION_HANDLE_REPORTS);

    protected async Task SetReporting(bool enabled, bool requireDetails)
    {
        var settings = await DbContext.ModelSettings.SingleAsync();
        settings.EnableModelReporting = enabled;
        settings.RequireReportDetails = requireDetails;
        await DbContext.SaveChangesAsync();
        ServiceScope.ServiceProvider.GetRequiredService<ISiteModelAdvancedPolicy>().Invalidate();
    }

    protected async Task<Report> SeedReport(
        ReportType type = ReportType.Model,
        Guid? targetId = null,
        Guid? reporterId = null,
        ReportReason reason = ReportReason.Spam,
        string description = "seeded report",
        bool isResolved = false,
        DateTime? createdAt = null,
        string resolution = "",
        Guid? resolvedById = null,
        DateTime? resolvedAt = null)
    {
        var reporter = reporterId ?? (await CreateTestUser(password: Password)).Id;
        var stamp = createdAt ?? DateTime.UtcNow;
        var report = new Report
        {
            Id = Guid.NewGuid(),
            Type = type,
            TargetId = targetId ?? Guid.NewGuid(),
            ReporterId = reporter,
            Reason = reason,
            Description = description,
            IsResolved = isResolved,
            Resolution = resolution,
            ResolvedAt = resolvedAt,
            ResolvedById = resolvedById,
            CreatedAt = stamp,
            CreatedById = reporter,
            UpdatedAt = stamp,
            UpdatedById = reporter
        };
        DbContext.Reports.Add(report);
        await DbContext.SaveChangesAsync();
        return report;
    }

    protected async Task<Report?> FindReportAsync(Guid reportId)
    {
        DbContext.ChangeTracker.Clear();
        return await DbContext.Reports.AsNoTracking().FirstOrDefaultAsync(report => report.Id == reportId);
    }

    protected async Task<int> CountReportsAsync()
    {
        DbContext.ChangeTracker.Clear();
        return await DbContext.Reports.AsNoTracking().CountAsync();
    }

    protected static string QueryDate(DateTime value) => Uri.EscapeDataString(value.ToString("o"));

    protected static async Task<JsonElement> ReadBody(HttpResponseMessage response)
    {
        using var document = JsonDocument.Parse(await response.Content.ReadAsStringAsync());
        return document.RootElement.Clone();
    }
}
