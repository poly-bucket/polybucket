using System.Net;
using System.Net.Http.Json;
using Microsoft.EntityFrameworkCore;
using Shouldly;

namespace PolyBucket.Api.Tests.Features.SystemSettings.BulkUpdateFileSettings;

[Collection("TestCollection")]
public class BulkUpdateFileSettingsIntegrationTests : SystemSettingsHostTest
{
    public BulkUpdateFileSettingsIntegrationTests(TestCollectionFixture testFixture) : base(testFixture)
    {
    }

    [Fact(DisplayName = "When the caller is anonymous, bulk update file settings returns Unauthorized.")]
    public async Task BulkUpdate_Anonymous_Returns401()
    {
        // Arrange
        await ResetStateAsync();
        using var client = AnonymousClient();

        // Act
        var response = await client.PostAsJsonAsync("/api/system-settings/file-settings/bulk-update", new { ids = Array.Empty<Guid>(), enabled = true });

        // Assert
        response.StatusCode.ShouldBe(HttpStatusCode.Unauthorized);
    }

    [Fact(DisplayName = "When the bearer token is invalid, bulk update file settings returns Unauthorized.")]
    public async Task BulkUpdate_InvalidBearer_Returns401()
    {
        // Arrange
        await ResetStateAsync();
        using var client = InvalidBearerClient();

        // Act
        var response = await client.PostAsJsonAsync("/api/system-settings/file-settings/bulk-update", new { ids = new[] { Guid.NewGuid() }, enabled = true });

        // Assert
        response.StatusCode.ShouldBe(HttpStatusCode.Unauthorized);
    }

    [Fact(DisplayName = "When the signed-in user lacks system settings, bulk update file settings returns Forbidden.")]
    public async Task BulkUpdate_User_Returns403()
    {
        // Arrange
        await ResetStateAsync();
        using var client = await UserClientAsync("bulk-file-user@polybucket.test");

        // Act
        var response = await client.PostAsJsonAsync("/api/system-settings/file-settings/bulk-update", new { ids = new[] { Guid.NewGuid() }, enabled = false });

        // Assert
        response.StatusCode.ShouldBe(HttpStatusCode.Forbidden);
    }

    [Fact(DisplayName = "When ids are null or empty, bulk update file settings returns BadRequest.")]
    public async Task BulkUpdate_MissingIds_Returns400()
    {
        // Arrange
        await ResetStateAsync();
        using var client = await PermissionClientAsync("bulk-file-empty@polybucket.test");

        // Act
        var empty = await client.PostAsJsonAsync("/api/system-settings/file-settings/bulk-update", new { ids = Array.Empty<Guid>(), enabled = true });
        var missing = await client.PostAsync("/api/system-settings/file-settings/bulk-update", Json("""{"ids":null,"enabled":true}"""));

        // Assert
        empty.StatusCode.ShouldBe(HttpStatusCode.BadRequest);
        missing.StatusCode.ShouldBe(HttpStatusCode.BadRequest);
    }

    [Fact(DisplayName = "When the same id is sent twice, bulk update changes that row once.")]
    public async Task BulkUpdate_DuplicateId_UpdatesOnce()
    {
        // Arrange
        await ResetStateAsync();
        await SeedSetupAsync();
        var row = await DbContext.FileTypeSettings.AsNoTracking().FirstAsync(item => item.FileExtension == ".stl");
        using var client = await PermissionClientAsync("bulk-file-dup@polybucket.test");

        // Act
        var response = await client.PostAsJsonAsync(
            "/api/system-settings/file-settings/bulk-update",
            new { ids = new[] { row.Id, row.Id }, enabled = false });

        // Assert
        response.StatusCode.ShouldBe(HttpStatusCode.OK);
        var body = await ReadJsonAsync(response);
        body.GetProperty("updatedCount").GetInt32().ShouldBe(1);
        DbContext.ChangeTracker.Clear();
        var saved = await DbContext.FileTypeSettings.AsNoTracking().SingleAsync(item => item.Id == row.Id);
        saved.Enabled.ShouldBeFalse();
    }

    [Fact(DisplayName = "When an id is unknown, bulk update returns Ok and marks that item as failed.")]
    public async Task BulkUpdate_UnknownId_ReturnsItemFailure()
    {
        // Arrange
        await ResetStateAsync();
        var missing = Guid.NewGuid();
        using var client = await PermissionClientAsync("bulk-file-missing@polybucket.test");

        // Act
        var response = await client.PostAsJsonAsync(
            "/api/system-settings/file-settings/bulk-update",
            new { ids = new[] { missing }, enabled = true });

        // Assert
        response.StatusCode.ShouldBe(HttpStatusCode.OK);
        var body = await ReadJsonAsync(response);
        body.GetProperty("results")[0].GetProperty("success").GetBoolean().ShouldBeFalse();
        body.GetProperty("failedCount").GetInt32().ShouldBe(1);
    }

    [Fact(DisplayName = "When a file type is disabled, AllowedFileTypes follows the enabled rows.")]
    public async Task BulkUpdate_Disable_SyncsAllowedFileTypes()
    {
        // Arrange
        await ResetStateAsync();
        await SeedSetupAsync();
        var stl = await DbContext.FileTypeSettings.AsNoTracking().SingleAsync(item => item.FileExtension == ".stl");
        using var client = await PermissionClientAsync("bulk-file-sync@polybucket.test");

        // Act
        var response = await client.PostAsJsonAsync(
            "/api/system-settings/file-settings/bulk-update",
            new { ids = new[] { stl.Id }, enabled = false });

        // Assert
        response.StatusCode.ShouldBe(HttpStatusCode.OK);
        DbContext.ChangeTracker.Clear();
        var setup = await DbContext.SystemSetups.AsNoTracking().SingleAsync();
        setup.AllowedFileTypes.ShouldNotContain(".stl");
        setup.AllowedFileTypes.ShouldContain(".obj");
    }

    [Fact(DisplayName = "When the Admin role grant is removed, bulk update file settings still returns Ok.")]
    public async Task BulkUpdate_AdminWithoutRoleGrant_Returns200()
    {
        // Arrange
        await ResetStateAsync();
        await SeedSetupAsync();
        var row = await DbContext.FileTypeSettings.AsNoTracking().FirstAsync();
        await using var suspension = await SuspendAdminSystemSettingsGrantAsync();
        var session = await AdminSessionAsync("bulk-file-admin@polybucket.test");
        using var client = session.Client;

        // Act
        var response = await client.PostAsJsonAsync(
            "/api/system-settings/file-settings/bulk-update",
            new { ids = new[] { row.Id }, enabled = true });

        // Assert
        response.StatusCode.ShouldBe(HttpStatusCode.OK);
    }
}
