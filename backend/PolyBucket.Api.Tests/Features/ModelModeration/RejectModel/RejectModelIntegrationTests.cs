using System.Net;
using System.Net.Http.Json;
using Microsoft.EntityFrameworkCore;
using PolyBucket.Api.Features.ACL.Domain;
using Shouldly;
using Xunit;

namespace PolyBucket.Api.Tests.Features.ModelModeration.RejectModel;

[Collection("TestCollection")]
public class RejectModelIntegrationTests : ModelModerationIntegrationTest
{
    public RejectModelIntegrationTests(TestCollectionFixture testFixture) : base(testFixture)
    {
    }

    [Fact(DisplayName = "When the caller is anonymous, reject returns Unauthorized.")]
    public async Task RejectModel_Anonymous_ReturnsUnauthorized()
    {
        // Arrange
        await ResetStateAsync();
        using var client = Factory.CreateClient();

        // Act
        var response = await client.PostAsJsonAsync($"/api/moderation/models/{Guid.NewGuid()}/reject", new { reason = "no" });

        // Assert
        response.StatusCode.ShouldBe(HttpStatusCode.Unauthorized);
    }

    [Fact(DisplayName = "When the caller can approve but cannot reject, reject returns Forbidden.")]
    public async Task RejectModel_ApproveOnly_ReturnsForbidden()
    {
        // Arrange
        await ResetStateAsync();
        var library = await SeedLibraryAsync();
        await CreateUserWithPermissionsAsync("reject-approve-only@test.com", PermissionConstants.MODERATION_APPROVE_MODELS);
        using var client = await AuthorizedClient("reject-approve-only@test.com");

        // Act
        var response = await client.PostAsJsonAsync(
            $"/api/moderation/models/{library.PendingPublic.Id}/reject",
            new { reason = "Not this role" });

        // Assert
        response.StatusCode.ShouldBe(HttpStatusCode.Forbidden);
        var record = await FindRecordAsync(library.PendingPublic.Id);
        record.Status.ShouldBe(ModelModerationStatus.Pending);
    }

    [Fact(DisplayName = "When model rejection is disabled, reject returns Forbidden and the record stays pending.")]
    public async Task RejectModel_Disabled_ReturnsForbidden()
    {
        // Arrange
        await ResetStateAsync();
        var library = await SeedLibraryAsync();
        await SetRejectionPolicyAsync(enabled: false, requireReason: true);
        await CreateUserWithPermissionsAsync("reject-disabled@test.com", PermissionConstants.MODERATION_REJECT_MODELS);
        using var client = await AuthorizedClient("reject-disabled@test.com");

        // Act
        var response = await client.PostAsJsonAsync(
            $"/api/moderation/models/{library.PendingPublic.Id}/reject",
            new { reason = "Still blocked" });

        // Assert
        response.StatusCode.ShouldBe(HttpStatusCode.Forbidden);
        var record = await FindRecordAsync(library.PendingPublic.Id);
        record.Status.ShouldBe(ModelModerationStatus.Pending);
    }

    [Fact(DisplayName = "When a reason is required and missing, reject returns BadRequest.")]
    public async Task RejectModel_MissingReason_ReturnsBadRequest()
    {
        // Arrange
        await ResetStateAsync();
        var library = await SeedLibraryAsync();
        await SetRejectionPolicyAsync(enabled: true, requireReason: true);
        await CreateUserWithPermissionsAsync("reject-blank@test.com", PermissionConstants.MODERATION_REJECT_MODELS);
        using var client = await AuthorizedClient("reject-blank@test.com");

        // Act
        var response = await client.PostAsJsonAsync($"/api/moderation/models/{library.PendingPublic.Id}/reject", new { });

        // Assert
        response.StatusCode.ShouldBe(HttpStatusCode.BadRequest);
        var record = await FindRecordAsync(library.PendingPublic.Id);
        record.Status.ShouldBe(ModelModerationStatus.Pending);
    }

    [Fact(DisplayName = "When a reason is required and blank, reject returns BadRequest.")]
    public async Task RejectModel_WhitespaceReason_ReturnsBadRequest()
    {
        // Arrange
        await ResetStateAsync();
        var library = await SeedLibraryAsync();
        await SetRejectionPolicyAsync(enabled: true, requireReason: true);
        await CreateUserWithPermissionsAsync("reject-space@test.com", PermissionConstants.MODERATION_REJECT_MODELS);
        using var client = await AuthorizedClient("reject-space@test.com");

        // Act
        var response = await client.PostAsJsonAsync(
            $"/api/moderation/models/{library.PendingPublic.Id}/reject",
            new { reason = "   " });

        // Assert
        response.StatusCode.ShouldBe(HttpStatusCode.BadRequest);
    }

    [Fact(DisplayName = "When a pending model is rejected, it leaves the queue and the author is notified.")]
    public async Task RejectModel_Pending_ReturnsNoContent()
    {
        // Arrange
        await ResetStateAsync();
        var library = await SeedLibraryAsync();
        await SetRejectionPolicyAsync(enabled: true, requireReason: true);
        var rejecter = await CreateUserWithPermissionsAsync("reject-ok@test.com", PermissionConstants.MODERATION_REJECT_MODELS);
        await CreateUserWithPermissionsAsync("reject-viewer@test.com", PermissionConstants.MODERATION_VIEW_QUEUE);
        using var client = await AuthorizedClient(rejecter.Email);
        using var viewer = await AuthorizedClient("reject-viewer@test.com");
        using var authorClient = await AuthorizedClient(library.Author.Email);
        const string reason = "The mesh is open.";

        // Act
        var response = await client.PostAsJsonAsync(
            $"/api/moderation/models/{library.PendingPublic.Id}/reject",
            new { reason });

        // Assert
        response.StatusCode.ShouldBe(HttpStatusCode.NoContent);
        var record = await FindRecordAsync(library.PendingPublic.Id);
        record.Status.ShouldBe(ModelModerationStatus.Rejected);
        record.RejectionReason.ShouldBe(reason);
        var stored = await ReloadModelAsync(library.PendingPublic.Id);
        stored.IsPublic.ShouldBeFalse();
        var queue = await viewer.GetAsync("/api/moderation/models?page=1&pageSize=20");
        (await queue.Content.ReadAsStringAsync()).ShouldNotContain(library.PendingPublic.Name);
        var rejected = await viewer.GetAsync("/api/moderation/models/rejected?page=1&pageSize=20");
        var rejectedBody = await rejected.Content.ReadAsStringAsync();
        rejectedBody.ShouldContain(library.PendingPublic.Name);
        rejectedBody.ShouldContain(reason);
        var catalog = await authorClient.GetAsync("/api/models?page=1&take=20");
        (await catalog.Content.ReadAsStringAsync()).ShouldNotContain(library.PendingPublic.Name);
        var notices = await FindNoticesAsync(library.Author.Id, NotificationType.ModelRejected);
        notices.Count.ShouldBe(1);
        notices[0].Message.ShouldContain(reason);
        var audit = await FindAuditAsync(library.PendingPublic.Id, ModerationAction.Reject);
        audit.ShouldNotBeNull();
        audit.ModerationNotes.ShouldBe(reason);
        audit.PerformedByUserId.ShouldBe(rejecter.Id);
    }

    [Fact(DisplayName = "When the model is not pending, reject returns Conflict.")]
    public async Task RejectModel_NotPending_ReturnsConflict()
    {
        // Arrange
        await ResetStateAsync();
        var library = await SeedLibraryAsync();
        await SetRejectionPolicyAsync(enabled: true, requireReason: false);
        await CreateUserWithPermissionsAsync("reject-conflict@test.com", PermissionConstants.MODERATION_REJECT_MODELS);
        using var client = await AuthorizedClient("reject-conflict@test.com");

        // Act
        var response = await client.PostAsJsonAsync(
            $"/api/moderation/models/{library.ApprovedByReviewer.Id}/reject",
            new { reason = "Too late" });

        // Assert
        response.StatusCode.ShouldBe(HttpStatusCode.Conflict);
    }

    [Fact(DisplayName = "When the model id is unknown, reject returns NotFound.")]
    public async Task RejectModel_Missing_ReturnsNotFound()
    {
        // Arrange
        await ResetStateAsync();
        await SetRejectionPolicyAsync(enabled: true, requireReason: false);
        await CreateUserWithPermissionsAsync("reject-missing@test.com", PermissionConstants.MODERATION_REJECT_MODELS);
        using var client = await AuthorizedClient("reject-missing@test.com");

        // Act
        var response = await client.PostAsJsonAsync(
            $"/api/moderation/models/{Guid.NewGuid()}/reject",
            new { reason = "Missing model" });

        // Assert
        response.StatusCode.ShouldBe(HttpStatusCode.NotFound);
    }

    private async Task<ModelModerationRecord> FindRecordAsync(Guid modelId)
    {
        DbContext.ChangeTracker.Clear();
        return await DbContext.ModelModerationRecords.AsNoTracking().FirstAsync(record => record.ModelId == modelId);
    }
}
