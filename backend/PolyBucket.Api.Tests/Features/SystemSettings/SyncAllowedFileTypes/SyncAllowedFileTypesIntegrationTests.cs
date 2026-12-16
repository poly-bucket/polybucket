using System.Net;
using Microsoft.EntityFrameworkCore;
using Shouldly;

namespace PolyBucket.Api.Tests.Features.SystemSettings.SyncAllowedFileTypes;

[Collection("TestCollection")]
public class SyncAllowedFileTypesIntegrationTests : SystemSettingsHostTest
{
    public SyncAllowedFileTypesIntegrationTests(TestCollectionFixture testFixture) : base(testFixture)
    {
    }

    [Fact(DisplayName = "When the caller is anonymous, sync allowed file types returns Unauthorized.")]
    public async Task Sync_Anonymous_Returns401()
    {
        // Arrange
        await ResetStateAsync();
        using var client = AnonymousClient();

        // Act
        var response = await client.PostAsync("/api/system-settings/file-settings/sync-allowed-types", null);

        // Assert
        response.StatusCode.ShouldBe(HttpStatusCode.Unauthorized);
    }

    [Fact(DisplayName = "When the bearer token is invalid, sync allowed file types returns Unauthorized.")]
    public async Task Sync_InvalidBearer_Returns401()
    {
        // Arrange
        await ResetStateAsync();
        using var client = InvalidBearerClient();

        // Act
        var response = await client.PostAsync("/api/system-settings/file-settings/sync-allowed-types", null);

        // Assert
        response.StatusCode.ShouldBe(HttpStatusCode.Unauthorized);
    }

    [Fact(DisplayName = "When the signed-in user lacks system settings, sync allowed file types returns Forbidden.")]
    public async Task Sync_User_Returns403()
    {
        // Arrange
        await ResetStateAsync();
        using var client = await UserClientAsync("sync-file-user@polybucket.test");

        // Act
        var response = await client.PostAsync("/api/system-settings/file-settings/sync-allowed-types", null);

        // Assert
        response.StatusCode.ShouldBe(HttpStatusCode.Forbidden);
    }

    [Fact(DisplayName = "When no system setup row exists, sync allowed file types returns BadRequest.")]
    public async Task Sync_NoSetup_Returns400()
    {
        // Arrange
        await ResetStateAsync();
        using var client = await PermissionClientAsync("sync-file-missing@polybucket.test");

        // Act
        var response = await client.PostAsync("/api/system-settings/file-settings/sync-allowed-types", null);

        // Assert
        response.StatusCode.ShouldBe(HttpStatusCode.BadRequest);
    }

    [Fact(DisplayName = "When file types are enabled and disabled, sync allowed file types keeps only the enabled extensions.")]
    public async Task Sync_EnabledOnly_UpdatesDerivedList()
    {
        // Arrange
        await ResetStateAsync();
        await SeedSetupAsync();
        var stl = await DbContext.FileTypeSettings.SingleAsync(item => item.FileExtension == ".stl");
        stl.Enabled = false;
        await DbContext.SaveChangesAsync();
        DbContext.ChangeTracker.Clear();
        using var client = await PermissionClientAsync("sync-file-enabled@polybucket.test");

        // Act
        var response = await client.PostAsync("/api/system-settings/file-settings/sync-allowed-types", null);

        // Assert
        response.StatusCode.ShouldBe(HttpStatusCode.OK);
        var derived = (await ReadJsonAsync(response)).GetProperty("derivedAllowedFileTypes").GetString() ?? string.Empty;
        derived.ShouldNotContain(".stl");
        derived.ShouldContain(".obj");
        DbContext.ChangeTracker.Clear();
        (await DbContext.SystemSetups.AsNoTracking().SingleAsync()).AllowedFileTypes.ShouldBe(derived);
    }

    [Fact(DisplayName = "When the Admin role grant is removed, sync allowed file types still returns Ok.")]
    public async Task Sync_AdminWithoutRoleGrant_Returns200()
    {
        // Arrange
        await ResetStateAsync();
        await SeedSetupAsync();
        await using var suspension = await SuspendAdminSystemSettingsGrantAsync();
        var session = await AdminSessionAsync("sync-file-admin@polybucket.test");
        using var client = session.Client;

        // Act
        var response = await client.PostAsync("/api/system-settings/file-settings/sync-allowed-types", null);

        // Assert
        response.StatusCode.ShouldBe(HttpStatusCode.OK);
    }
}
