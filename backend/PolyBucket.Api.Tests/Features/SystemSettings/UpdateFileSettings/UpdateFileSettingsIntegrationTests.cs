using System.Net;
using System.Net.Http.Json;
using Microsoft.EntityFrameworkCore;
using Shouldly;
using Xunit;

namespace PolyBucket.Api.Tests.Features.SystemSettings.UpdateFileSettings;

[Collection("TestCollection")]
public class UpdateFileSettingsIntegrationTests : SystemSettingsHostTest
{
    public UpdateFileSettingsIntegrationTests(TestCollectionFixture testFixture) : base(testFixture)
    {
    }

    [Fact(DisplayName = "When unauthenticated, UpdateFileSettings returns the expected status.")]
    public async Task UpdateFileSettings_Unauthenticated_ReturnsExpectedStatus()
    {
        // Arrange
        await ResetStateAsync();
        var client = Factory.CreateClient();
        var request = new HttpRequestMessage(new HttpMethod("PUT"), "/api/system-settings/file-settings");

        // Act
        var response = await client.SendAsync(request);

        // Assert
        response.StatusCode.ShouldBe(HttpStatusCode.Unauthorized);
    }

    [Fact(DisplayName = "When the bearer token is invalid, update file settings returns Unauthorized.")]
    public async Task UpdateFileSettings_InvalidBearer_Returns401()
    {
        // Arrange
        await ResetStateAsync();
        using var client = InvalidBearerClient();

        // Act
        var response = await client.PutAsJsonAsync("/api/system-settings/file-settings", ValidBody(Guid.NewGuid(), ".stl", 5));

        // Assert
        response.StatusCode.ShouldBe(HttpStatusCode.Unauthorized);
    }

    [Fact(DisplayName = "When the signed-in user lacks system settings, update file settings returns Forbidden.")]
    public async Task UpdateFileSettings_User_Returns403()
    {
        // Arrange
        await ResetStateAsync();
        using var client = await UserClientAsync("update-file-user@polybucket.test");

        // Act
        var response = await client.PutAsJsonAsync("/api/system-settings/file-settings", ValidBody(Guid.NewGuid(), ".stl", 5));

        // Assert
        response.StatusCode.ShouldBe(HttpStatusCode.Forbidden);
    }

    [Fact(DisplayName = "When the extension is empty or too long, or the type file limit is out of range, update file settings returns BadRequest.")]
    public async Task UpdateFileSettings_InvalidBody_Returns400()
    {
        // Arrange
        await ResetStateAsync();
        var row = await DbContext.FileTypeSettings.AsNoTracking().FirstAsync();
        using var client = await PermissionClientAsync("update-file-invalid@polybucket.test");

        // Act
        var empty = await client.PutAsJsonAsync("/api/system-settings/file-settings", ValidBody(row.Id, string.Empty, 5));
        var longExtension = await client.PutAsJsonAsync("/api/system-settings/file-settings", ValidBody(row.Id, new string('a', 21), 5));
        var zero = await client.PutAsJsonAsync("/api/system-settings/file-settings", ValidBody(row.Id, ".stl", 0));
        var high = await client.PutAsJsonAsync("/api/system-settings/file-settings", ValidBody(row.Id, ".stl", 1001));

        // Assert
        empty.StatusCode.ShouldBe(HttpStatusCode.BadRequest);
        longExtension.StatusCode.ShouldBe(HttpStatusCode.BadRequest);
        zero.StatusCode.ShouldBe(HttpStatusCode.BadRequest);
        high.StatusCode.ShouldBe(HttpStatusCode.BadRequest);
    }

    [Fact(DisplayName = "When the file type id is unknown, update file settings returns BadRequest.")]
    public async Task UpdateFileSettings_UnknownId_Returns400()
    {
        // Arrange
        await ResetStateAsync();
        using var client = await PermissionClientAsync("update-file-missing@polybucket.test");

        // Act
        var response = await client.PutAsJsonAsync("/api/system-settings/file-settings", ValidBody(Guid.NewGuid(), ".stl", 5));

        // Assert
        response.StatusCode.ShouldBe(HttpStatusCode.BadRequest);
    }

    [Fact(DisplayName = "When the body is valid, update file settings stores the row.")]
    public async Task UpdateFileSettings_Valid_Persists()
    {
        // Arrange
        await ResetStateAsync();
        var row = await DbContext.FileTypeSettings.AsNoTracking().SingleAsync(item => item.FileExtension == ".stl");
        using var client = await PermissionClientAsync("update-file-valid@polybucket.test");

        // Act
        var response = await client.PutAsJsonAsync(
            "/api/system-settings/file-settings",
            ValidBody(row.Id, ".stl", 8, "Mesh"));

        // Assert
        response.StatusCode.ShouldBe(HttpStatusCode.OK);
        DbContext.ChangeTracker.Clear();
        var saved = await DbContext.FileTypeSettings.AsNoTracking().SingleAsync(item => item.Id == row.Id);
        saved.DisplayName.ShouldBe("Mesh");
        saved.MaxPerUpload.ShouldBe(8);
    }

    [Fact(DisplayName = "When the Admin role grant is removed, update file settings still returns Ok.")]
    public async Task UpdateFileSettings_AdminWithoutRoleGrant_Returns200()
    {
        // Arrange
        await ResetStateAsync();
        var row = await DbContext.FileTypeSettings.AsNoTracking().FirstAsync();
        await using var suspension = await SuspendAdminSystemSettingsGrantAsync();
        var session = await AdminSessionAsync("update-file-admin@polybucket.test");
        using var client = session.Client;

        // Act
        var response = await client.PutAsJsonAsync("/api/system-settings/file-settings", ValidBody(row.Id, row.FileExtension, 6));

        // Assert
        response.StatusCode.ShouldBe(HttpStatusCode.OK);
    }

    private static object ValidBody(Guid id, string extension, int? maxPerUpload, string displayName = "Type")
    {
        return new
        {
            id,
            fileExtension = extension,
            enabled = true,
            maxFileSizeBytes = 1024 * 1024,
            maxPerUpload,
            displayName,
            description = "desc",
            mimeType = "application/octet-stream",
            category = "3D",
            priority = 1
        };
    }
}
