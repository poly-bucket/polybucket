using System;
using System.Linq;
using System.Net;
using System.Net.Http;
using System.Net.Http.Headers;
using System.Net.Http.Json;
using System.Text.Json;
using System.Threading.Tasks;
using PolyBucket.Api.Features.Admin.GetModerationAuditLogs.Http;
using PolyBucket.Api.Tests.Features.ACL;
using PolyBucket.Database.Entities.ModelModeration;
using Shouldly;
using Xunit;

namespace PolyBucket.Api.Tests.Features.Admin.GetModerationAuditLogs;

[Collection("TestCollection")]
public class GetModerationAuditLogsIntegrationTests : BaseIntegrationTest
{
    private static readonly JsonSerializerOptions JsonOptions = new()
    {
        PropertyNameCaseInsensitive = true
    };

    public GetModerationAuditLogsIntegrationTests(TestCollectionFixture testFixture) : base(testFixture)
    {
    }

    [Fact(DisplayName = "When the caller has no token, audit logs returns 401.")]
    public async Task GetAuditLogs_NoToken_Returns401()
    {
        // Arrange
        await ResetStateAsync();
        using var client = Factory.CreateClient();

        // Act
        var response = await client.GetAsync("/api/admin/moderation/audit-logs");

        // Assert
        response.StatusCode.ShouldBe(HttpStatusCode.Unauthorized);
    }

    [Fact(DisplayName = "When the caller is a normal user, audit logs returns 403.")]
    public async Task GetAuditLogs_User_Returns403()
    {
        // Arrange
        await ResetStateAsync();
        var user = await UserFactory.CreateTestUser("audit-user@test.com");
        using var client = await CreateAuthorizedClient(user.Email);

        // Act
        var response = await client.GetAsync("/api/admin/moderation/audit-logs");

        // Assert
        response.StatusCode.ShouldBe(HttpStatusCode.Forbidden);
    }

    [Fact(DisplayName = "When the caller is an admin, audit logs returns page 1 with page size 20.")]
    public async Task GetAuditLogs_Admin_Returns200()
    {
        // Arrange
        await ResetStateAsync();
        using var client = await CreateRoleClient("audit-admin@test.com", "Admin");

        // Act
        var response = await client.GetAsync("/api/admin/moderation/audit-logs");

        // Assert
        response.StatusCode.ShouldBe(HttpStatusCode.OK);
        var body = await ReadBody(response);
        body.Page.ShouldBe(1);
        body.PageSize.ShouldBe(20);
        body.TotalCount.ShouldBe(0);
        body.TotalPages.ShouldBe(0);
        body.Logs.ShouldBeEmpty();
    }

    [Fact(DisplayName = "When the caller is a moderator, audit logs returns 200.")]
    public async Task GetAuditLogs_Moderator_Returns200()
    {
        // Arrange
        await ResetStateAsync();
        using var client = await CreateRoleClient("audit-moderator@test.com", "Moderator");

        // Act
        var response = await client.GetAsync("/api/admin/moderation/audit-logs");

        // Assert
        response.StatusCode.ShouldBe(HttpStatusCode.OK);
        var body = await ReadBody(response);
        body.Logs.ShouldBeEmpty();
    }

    [Fact(DisplayName = "When MODERATION_VIEW_AUDIT_LOG is granted on a custom role, audit logs returns 200.")]
    public async Task GetAuditLogs_CustomRoleWithPermission_Returns200()
    {
        // Arrange
        await ResetStateAsync();
        var user = await UserFactory.CreateTestUser("audit-custom@test.com");
        var role = await AclIntegrationUsers.AddRole(DbContext, ($"Au{Guid.NewGuid():N}")[..12], 40);
        await AclIntegrationUsers.Grant(DbContext, role.Id, PolyBucket.Api.Features.ACL.Domain.PermissionConstants.MODERATION_VIEW_AUDIT_LOG);
        await AclIntegrationUsers.SetPrimaryRole(DbContext, user.Id, role.Id);
        using var client = await CreateAuthorizedClient(user.Email);

        // Act
        var response = await client.GetAsync("/api/admin/moderation/audit-logs");

        // Assert
        response.StatusCode.ShouldBe(HttpStatusCode.OK);
    }

    [Fact(DisplayName = "When the first page is requested, audit logs returns the twenty newest rows.")]
    public async Task GetAuditLogs_DefaultPage_ReturnsNewestPage()
    {
        // Arrange
        await ResetStateAsync();
        var ids = await SeedOrderedLogsAsync(21);
        using var client = await CreateRoleClient("audit-page-admin@test.com", "Admin");

        // Act
        var response = await client.GetAsync("/api/admin/moderation/audit-logs");

        // Assert
        response.StatusCode.ShouldBe(HttpStatusCode.OK);
        var body = await ReadBody(response);
        body.Page.ShouldBe(1);
        body.PageSize.ShouldBe(20);
        body.TotalCount.ShouldBe(21);
        body.TotalPages.ShouldBe(2);
        body.Logs.Select(log => log.Id).ShouldBe(ids.Reverse().Take(20).Select(id => id.ToString()));
    }

    [Fact(DisplayName = "When page 2 is requested, audit logs returns the remaining row and the same totals.")]
    public async Task GetAuditLogs_SecondPage_ReturnsRemainder()
    {
        // Arrange
        await ResetStateAsync();
        var ids = await SeedOrderedLogsAsync(21);
        using var client = await CreateRoleClient("audit-page2-admin@test.com", "Admin");

        // Act
        var response = await client.GetAsync("/api/admin/moderation/audit-logs?page=2&pageSize=20");

        // Assert
        response.StatusCode.ShouldBe(HttpStatusCode.OK);
        var body = await ReadBody(response);
        body.Page.ShouldBe(2);
        body.PageSize.ShouldBe(20);
        body.TotalCount.ShouldBe(21);
        body.TotalPages.ShouldBe(2);
        body.Logs.Select(log => log.Id).ShouldBe(new[] { ids[0].ToString() });
    }

    [Fact(DisplayName = "When the page is past the end, audit logs returns an empty page and the same totals.")]
    public async Task GetAuditLogs_PagePastEnd_ReturnsEmptyPage()
    {
        // Arrange
        await ResetStateAsync();
        await SeedOrderedLogsAsync(21);
        using var client = await CreateRoleClient("audit-page3-admin@test.com", "Admin");

        // Act
        var response = await client.GetAsync("/api/admin/moderation/audit-logs?page=3&pageSize=20");

        // Assert
        response.StatusCode.ShouldBe(HttpStatusCode.OK);
        var body = await ReadBody(response);
        body.TotalCount.ShouldBe(21);
        body.TotalPages.ShouldBe(2);
        body.Logs.ShouldBeEmpty();
    }

    [Fact(DisplayName = "When action is approve, audit logs matches Approve without regard to case.")]
    public async Task GetAuditLogs_ActionFilter_IsCaseInsensitive()
    {
        // Arrange
        await ResetStateAsync();
        var seed = await SeedFiltersAsync();
        using var client = await CreateRoleClient("audit-action-admin@test.com", "Admin");

        // Act
        var response = await client.GetAsync("/api/admin/moderation/audit-logs?action=approve");

        // Assert
        response.StatusCode.ShouldBe(HttpStatusCode.OK);
        var body = await ReadBody(response);
        body.TotalCount.ShouldBe(2);
        body.TotalPages.ShouldBe(1);
        body.Logs.Select(log => log.Id).ShouldBe(new[] { seed.ApproveOnModel.ToString(), seed.ApproveOnOtherModel.ToString() });
        body.Logs.ShouldAllBe(log => log.Action == nameof(ModerationAction.Approve));
    }

    [Fact(DisplayName = "When action is not a moderation action, audit logs ignores the filter.")]
    public async Task GetAuditLogs_UnknownAction_IsIgnored()
    {
        // Arrange
        await ResetStateAsync();
        await SeedFiltersAsync();
        using var client = await CreateRoleClient("audit-unknown-admin@test.com", "Admin");

        // Act
        var response = await client.GetAsync("/api/admin/moderation/audit-logs?action=not-an-action");

        // Assert
        response.StatusCode.ShouldBe(HttpStatusCode.OK);
        var body = await ReadBody(response);
        body.TotalCount.ShouldBe(3);
        body.Logs.Count.ShouldBe(3);
    }

    [Fact(DisplayName = "When user id and model id are both set, audit logs applies both filters.")]
    public async Task GetAuditLogs_UserAndModelFilters_Combine()
    {
        // Arrange
        await ResetStateAsync();
        var seed = await SeedFiltersAsync();
        using var client = await CreateRoleClient("audit-both-admin@test.com", "Admin");

        // Act
        var response = await client.GetAsync(
            $"/api/admin/moderation/audit-logs?userId={seed.ActorId}&modelId={seed.ModelId}");

        // Assert
        response.StatusCode.ShouldBe(HttpStatusCode.OK);
        var body = await ReadBody(response);
        body.TotalCount.ShouldBe(1);
        body.Logs.Select(log => log.Id).ShouldBe(new[] { seed.ApproveOnModel.ToString() });
        body.Logs[0].PerformedByUserId.ShouldBe(seed.ActorId.ToString());
        body.Logs[0].ModelId.ShouldBe(seed.ModelId.ToString());
        body.Logs[0].PerformedByUser.Username.ShouldNotBeNullOrWhiteSpace();
        body.Logs[0].PerformedByUser.Email.ShouldBe("audit-actor@test.com");
    }

    [Fact(DisplayName = "When user id is not a GUID, audit logs ignores the filter.")]
    public async Task GetAuditLogs_InvalidUserId_IsIgnored()
    {
        // Arrange
        await ResetStateAsync();
        await SeedFiltersAsync();
        using var client = await CreateRoleClient("audit-bad-user-admin@test.com", "Admin");

        // Act
        var response = await client.GetAsync("/api/admin/moderation/audit-logs?userId=not-a-guid");

        // Assert
        response.StatusCode.ShouldBe(HttpStatusCode.OK);
        var body = await ReadBody(response);
        body.TotalCount.ShouldBe(3);
    }

    [Fact(DisplayName = "When model id is not a GUID, audit logs ignores the filter.")]
    public async Task GetAuditLogs_InvalidModelId_IsIgnored()
    {
        // Arrange
        await ResetStateAsync();
        await SeedFiltersAsync();
        using var client = await CreateRoleClient("audit-bad-model-admin@test.com", "Admin");

        // Act
        var response = await client.GetAsync("/api/admin/moderation/audit-logs?modelId=not-a-guid");

        // Assert
        response.StatusCode.ShouldBe(HttpStatusCode.OK);
        var body = await ReadBody(response);
        body.TotalCount.ShouldBe(3);
    }

    [Fact(DisplayName = "When a log has no actor, audit logs returns empty user fields.")]
    public async Task GetAuditLogs_NullActor_ReturnsEmptyUserFields()
    {
        // Arrange
        await ResetStateAsync();
        var logId = Guid.NewGuid();
        AddLog(logId, Guid.NewGuid(), ModerationAction.FlagForReview, null, DateTime.UtcNow);
        await DbContext.SaveChangesAsync();
        using var client = await CreateRoleClient("audit-null-actor-admin@test.com", "Admin");

        // Act
        var response = await client.GetAsync("/api/admin/moderation/audit-logs");

        // Assert
        response.StatusCode.ShouldBe(HttpStatusCode.OK);
        var body = await ReadBody(response);
        var log = body.Logs.ShouldHaveSingleItem();
        log.Id.ShouldBe(logId.ToString());
        log.PerformedByUserId.ShouldBe(string.Empty);
        log.PerformedByUser.Username.ShouldBe(string.Empty);
        log.PerformedByUser.Email.ShouldBe(string.Empty);
    }

    [Fact(DisplayName = "When page is 0, audit logs returns 400.")]
    public async Task GetAuditLogs_PageZero_Returns400()
    {
        // Arrange
        await ResetStateAsync();
        using var client = await CreateRoleClient("audit-page0-admin@test.com", "Admin");

        // Act
        var response = await client.GetAsync("/api/admin/moderation/audit-logs?page=0");

        // Assert
        response.StatusCode.ShouldBe(HttpStatusCode.BadRequest);
    }

    [Fact(DisplayName = "When page size is 0, audit logs returns 500.")]
    public async Task GetAuditLogs_PageSizeZero_Returns500()
    {
        // Arrange
        await ResetStateAsync();
        using var client = await CreateRoleClient("audit-size0-admin@test.com", "Admin");

        // Act
        var response = await client.GetAsync("/api/admin/moderation/audit-logs?pageSize=0");

        // Assert
        response.StatusCode.ShouldBe(HttpStatusCode.InternalServerError);
    }

    private async Task<HttpClient> CreateAuthorizedClient(string email)
    {
        var client = Factory.CreateClient();
        var token = await GetAuthTokenWithClient(client, email, "TestPassword123!");
        client.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue("Bearer", token);
        return client;
    }

    private async Task<HttpClient> CreateRoleClient(string email, string roleName)
    {
        var user = await UserFactory.CreateTestUser(email);
        var role = await AclIntegrationUsers.RequireRole(DbContext, roleName);
        await AclIntegrationUsers.SetPrimaryRole(DbContext, user.Id, role.Id);
        return await CreateAuthorizedClient(email);
    }

    private async Task<Guid[]> SeedOrderedLogsAsync(int count)
    {
        var actor = await UserFactory.CreateTestUser("audit-pager@test.com");
        var ids = new Guid[count];
        var origin = new DateTime(2024, 5, 1, 0, 0, 0, DateTimeKind.Utc);
        for (var index = 0; index < count; index++)
        {
            ids[index] = Guid.NewGuid();
            AddLog(ids[index], Guid.NewGuid(), ModerationAction.Edit, actor.Id, origin.AddMinutes(index));
        }

        await DbContext.SaveChangesAsync();
        return ids;
    }

    private async Task<FilterSeed> SeedFiltersAsync()
    {
        var actor = await UserFactory.CreateTestUser("audit-actor@test.com");
        var other = await UserFactory.CreateTestUser("audit-other@test.com");
        var modelId = Guid.NewGuid();
        var otherModelId = Guid.NewGuid();
        var approveOnModel = Guid.NewGuid();
        var approveOnOther = Guid.NewGuid();
        var origin = new DateTime(2024, 3, 1, 0, 0, 0, DateTimeKind.Utc);
        AddLog(approveOnOther, otherModelId, ModerationAction.Approve, actor.Id, origin);
        AddLog(approveOnModel, modelId, ModerationAction.Approve, actor.Id, origin.AddHours(2));
        AddLog(Guid.NewGuid(), otherModelId, ModerationAction.Reject, other.Id, origin.AddHours(1));
        await DbContext.SaveChangesAsync();
        return new FilterSeed(actor.Id, modelId, approveOnModel, approveOnOther);
    }

    private void AddLog(Guid id, Guid modelId, ModerationAction action, Guid? actorId, DateTime performedAt)
    {
        DbContext.ModerationAuditLogs.Add(new ModerationAuditLog
        {
            Id = id,
            ModelId = modelId,
            PerformedByUserId = actorId,
            Action = action,
            PerformedAt = performedAt,
            PreviousValues = "{}",
            NewValues = "{}",
            ModerationNotes = "seed",
            IPAddress = "127.0.0.1",
            UserAgent = "test"
        });
    }

    private static async Task<ModerationAuditResponseDto> ReadBody(HttpResponseMessage response)
    {
        var body = await response.Content.ReadFromJsonAsync<ModerationAuditResponseDto>(JsonOptions);
        body.ShouldNotBeNull();
        return body;
    }

    private sealed record FilterSeed(Guid ActorId, Guid ModelId, Guid ApproveOnModel, Guid ApproveOnOtherModel);
}
