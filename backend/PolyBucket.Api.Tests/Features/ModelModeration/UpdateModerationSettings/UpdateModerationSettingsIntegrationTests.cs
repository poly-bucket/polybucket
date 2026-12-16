using System.Net;
using System.Net.Http.Json;
using System.Text.Json;
using Microsoft.EntityFrameworkCore;
using PolyBucket.Api.Features.ACL.Domain;
using PolyBucket.Api.Features.ModelModeration.Domain;
using Shouldly;
using Xunit;

namespace PolyBucket.Api.Tests.Features.ModelModeration.UpdateModerationSettings;

[Collection("TestCollection")]
public class UpdateModerationSettingsIntegrationTests : ModelModerationIntegrationTest
{
    public UpdateModerationSettingsIntegrationTests(TestCollectionFixture testFixture) : base(testFixture)
    {
    }

    [Fact(DisplayName = "When the caller is anonymous, updating moderation settings returns Unauthorized.")]
    public async Task UpdateModerationSettings_Anonymous_ReturnsUnauthorized()
    {
        // Arrange
        await ResetStateAsync();
        using var client = Factory.CreateClient();

        // Act
        var response = await client.PutAsJsonAsync("/api/moderation/models/settings", Settings(autoApprove: true));

        // Assert
        response.StatusCode.ShouldBe(HttpStatusCode.Unauthorized);
    }

    [Fact(DisplayName = "When a moderator can view the queue, updating moderation settings returns Forbidden.")]
    public async Task UpdateModerationSettings_Moderator_ReturnsForbidden()
    {
        // Arrange
        await ResetStateAsync();
        await SeedModerationSettingsAsync(requireModeration: true, autoApprove: false);
        await CreateUserInRoleAsync("settings-moderator@test.com", "Moderator");
        using var client = await AuthorizedClient("settings-moderator@test.com");

        // Act
        var response = await client.PutAsJsonAsync("/api/moderation/models/settings", Settings(autoApprove: true));

        // Assert
        response.StatusCode.ShouldBe(HttpStatusCode.Forbidden);
    }

    [Fact(DisplayName = "When an admin saves moderation settings, the next read returns the same flags.")]
    public async Task UpdateModerationSettings_Admin_PersistsFlags()
    {
        // Arrange
        await ResetStateAsync();
        await SeedModerationSettingsAsync(requireModeration: true, autoApprove: false);
        await CreateUserInRoleAsync("settings-admin@test.com", "Admin");
        await CreateUserWithPermissionsAsync("settings-reader@test.com", PermissionConstants.MODERATION_VIEW_QUEUE);
        using var admin = await AuthorizedClient("settings-admin@test.com");
        using var reader = await AuthorizedClient("settings-reader@test.com");

        // Act
        var response = await admin.PutAsJsonAsync("/api/moderation/models/settings", Settings(autoApprove: true));

        // Assert
        response.StatusCode.ShouldBe(HttpStatusCode.OK);
        using var saved = JsonDocument.Parse(await response.Content.ReadAsStringAsync());
        saved.RootElement.GetProperty("autoApproveModels").GetBoolean().ShouldBeTrue();
        var followUp = await reader.GetAsync("/api/moderation/models/settings");
        followUp.StatusCode.ShouldBe(HttpStatusCode.OK);
        using var loaded = JsonDocument.Parse(await followUp.Content.ReadAsStringAsync());
        loaded.RootElement.GetProperty("requireModeration").GetBoolean().ShouldBeTrue();
        loaded.RootElement.GetProperty("autoApproveModels").GetBoolean().ShouldBeTrue();
    }

    [Fact(DisplayName = "When auto-approve is on, a new public model skips the queue. When it is off, the model waits.")]
    public async Task UpdateModerationSettings_AutoApprove_ChangesTheNextUpload()
    {
        // Arrange
        await ResetStateAsync();
        await SeedModerationSettingsAsync(requireModeration: true, autoApprove: false);
        var author = await CreateTestUser("settings-author@test.com", Password);
        await CreateUserInRoleAsync("settings-admin-flow@test.com", "Admin");
        await CreateUserWithPermissionsAsync("settings-queue@test.com", PermissionConstants.MODERATION_VIEW_QUEUE);
        using var admin = await AuthorizedClient("settings-admin-flow@test.com");
        using var authorClient = await AuthorizedClient(author.Email);
        using var viewer = await AuthorizedClient("settings-queue@test.com");

        // Act
        var enable = await admin.PutAsJsonAsync("/api/moderation/models/settings", Settings(autoApprove: true));
        var autoUpload = await UploadPublicModelAsync(authorClient, "Auto Model");
        var disable = await admin.PutAsJsonAsync("/api/moderation/models/settings", Settings(autoApprove: false));
        var queuedUpload = await UploadPublicModelAsync(authorClient, "Queued By Settings");

        // Assert
        enable.StatusCode.ShouldBe(HttpStatusCode.OK);
        autoUpload.StatusCode.ShouldBe(HttpStatusCode.Created);
        disable.StatusCode.ShouldBe(HttpStatusCode.OK);
        queuedUpload.StatusCode.ShouldBe(HttpStatusCode.Created);
        var autoId = ExtractModelId(await autoUpload.Content.ReadAsStringAsync());
        var queuedId = ExtractModelId(await queuedUpload.Content.ReadAsStringAsync());
        var queue = await viewer.GetStringAsync("/api/moderation/models?page=1&pageSize=20");
        queue.ShouldNotContain("Auto Model");
        queue.ShouldContain("Queued By Settings");
        var autoRecord = await FindRecordAsync(autoId);
        var queuedRecord = await FindRecordAsync(queuedId);
        autoRecord.Status.ShouldBe(ModelModerationStatus.Approved);
        queuedRecord.Status.ShouldBe(ModelModerationStatus.Pending);
    }

    private static ModerationSettingsDto Settings(bool autoApprove) => new()
    {
        RequireModeration = true,
        AutoApproveModels = autoApprove,
        RequireUploadModeration = true,
        RequireModeratorApproval = true,
        AutoApproveVerifiedUsers = false
    };

    private async Task<ModelModerationRecord> FindRecordAsync(Guid modelId)
    {
        DbContext.ChangeTracker.Clear();
        return await DbContext.ModelModerationRecords.AsNoTracking().FirstAsync(record => record.ModelId == modelId);
    }
}
