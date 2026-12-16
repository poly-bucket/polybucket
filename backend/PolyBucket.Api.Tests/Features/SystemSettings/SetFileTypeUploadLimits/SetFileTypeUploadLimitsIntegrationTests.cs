using System.Net;
using System.Net.Http.Json;
using Microsoft.EntityFrameworkCore;
using Shouldly;

namespace PolyBucket.Api.Tests.Features.SystemSettings.SetFileTypeUploadLimits;

[Collection("TestCollection")]
public class SetFileTypeUploadLimitsIntegrationTests : SystemSettingsHostTest
{
    public SetFileTypeUploadLimitsIntegrationTests(TestCollectionFixture testFixture) : base(testFixture)
    {
    }

    [Fact(DisplayName = "When the caller is anonymous, set file type upload limits returns Unauthorized.")]
    public async Task SetLimits_Anonymous_Returns401()
    {
        // Arrange
        await ResetStateAsync();
        using var client = AnonymousClient();

        // Act
        var response = await client.PostAsJsonAsync("/api/system-settings/file-settings/upload-limits", new { applyToAll = true, maxPerUpload = 1 });

        // Assert
        response.StatusCode.ShouldBe(HttpStatusCode.Unauthorized);
    }

    [Fact(DisplayName = "When the bearer token is invalid, set file type upload limits returns Unauthorized.")]
    public async Task SetLimits_InvalidBearer_Returns401()
    {
        // Arrange
        await ResetStateAsync();
        using var client = InvalidBearerClient();

        // Act
        var response = await client.PostAsJsonAsync("/api/system-settings/file-settings/upload-limits", new { applyToAll = true, maxPerUpload = 1 });

        // Assert
        response.StatusCode.ShouldBe(HttpStatusCode.Unauthorized);
    }

    [Fact(DisplayName = "When the signed-in user lacks system settings, set file type upload limits returns Forbidden.")]
    public async Task SetLimits_User_Returns403()
    {
        // Arrange
        await ResetStateAsync();
        using var client = await UserClientAsync("limits-user@polybucket.test");

        // Act
        var response = await client.PostAsJsonAsync("/api/system-settings/file-settings/upload-limits", new { applyToAll = true, maxPerUpload = 1 });

        // Assert
        response.StatusCode.ShouldBe(HttpStatusCode.Forbidden);
    }

    [Fact(DisplayName = "When the type file limit is 0 or 1001, set file type upload limits returns BadRequest.")]
    public async Task SetLimits_OutOfRange_Returns400()
    {
        // Arrange
        await ResetStateAsync();
        using var client = await PermissionClientAsync("limits-range@polybucket.test");

        // Act
        var zero = await client.PostAsJsonAsync("/api/system-settings/file-settings/upload-limits", new { applyToAll = true, maxPerUpload = 0 });
        var high = await client.PostAsJsonAsync("/api/system-settings/file-settings/upload-limits", new { applyToAll = true, maxPerUpload = 1001 });

        // Assert
        zero.StatusCode.ShouldBe(HttpStatusCode.BadRequest);
        high.StatusCode.ShouldBe(HttpStatusCode.BadRequest);
    }

    [Fact(DisplayName = "When no ids are sent and apply-to-all is off, set file type upload limits returns BadRequest.")]
    public async Task SetLimits_NoIds_Returns400()
    {
        // Arrange
        await ResetStateAsync();
        using var client = await PermissionClientAsync("limits-noids@polybucket.test");

        // Act
        var response = await client.PostAsJsonAsync("/api/system-settings/file-settings/upload-limits", new { applyToAll = false, ids = Array.Empty<Guid>(), maxPerUpload = 2 });

        // Assert
        response.StatusCode.ShouldBe(HttpStatusCode.BadRequest);
    }

    [Fact(DisplayName = "When the limit is 1 or 1000, set file type upload limits stores that value.")]
    public async Task SetLimits_Boundaries_Persist()
    {
        // Arrange
        await ResetStateAsync();
        var low = await DbContext.FileTypeSettings.AsNoTracking().SingleAsync(item => item.FileExtension == ".stl");
        var high = await DbContext.FileTypeSettings.AsNoTracking().SingleAsync(item => item.FileExtension == ".obj");
        using var client = await PermissionClientAsync("limits-bounds@polybucket.test");

        // Act
        var one = await client.PostAsJsonAsync("/api/system-settings/file-settings/upload-limits", new { ids = new[] { low.Id }, maxPerUpload = 1 });
        var thousand = await client.PostAsJsonAsync("/api/system-settings/file-settings/upload-limits", new { ids = new[] { high.Id }, maxPerUpload = 1000 });

        // Assert
        one.StatusCode.ShouldBe(HttpStatusCode.OK);
        thousand.StatusCode.ShouldBe(HttpStatusCode.OK);
        DbContext.ChangeTracker.Clear();
        (await DbContext.FileTypeSettings.AsNoTracking().SingleAsync(item => item.Id == low.Id)).MaxPerUpload.ShouldBe(1);
        (await DbContext.FileTypeSettings.AsNoTracking().SingleAsync(item => item.Id == high.Id)).MaxPerUpload.ShouldBe(1000);
    }

    [Fact(DisplayName = "When the limit is null and apply-to-all is on, set file type upload limits clears every quota.")]
    public async Task SetLimits_ApplyToAllNull_ClearsQuota()
    {
        // Arrange
        await ResetStateAsync();
        using var client = await PermissionClientAsync("limits-clear@polybucket.test");

        // Act
        var response = await client.PostAsync("/api/system-settings/file-settings/upload-limits", Json("""{"applyToAll":true,"maxPerUpload":null}"""));

        // Assert
        response.StatusCode.ShouldBe(HttpStatusCode.OK);
        DbContext.ChangeTracker.Clear();
        var rows = await DbContext.FileTypeSettings.AsNoTracking().Where(item => item.DeletedAt == null).ToListAsync();
        rows.ShouldAllBe(item => item.MaxPerUpload == null);
    }

    [Fact(DisplayName = "When an id is unknown, set file type upload limits returns an item failure.")]
    public async Task SetLimits_UnknownId_ReturnsItemFailure()
    {
        // Arrange
        await ResetStateAsync();
        using var client = await PermissionClientAsync("limits-missing@polybucket.test");

        // Act
        var response = await client.PostAsJsonAsync(
            "/api/system-settings/file-settings/upload-limits",
            new { ids = new[] { Guid.NewGuid() }, maxPerUpload = 4 });

        // Assert
        response.StatusCode.ShouldBe(HttpStatusCode.OK);
        var body = await ReadJsonAsync(response);
        body.GetProperty("results")[0].GetProperty("success").GetBoolean().ShouldBeFalse();
        body.GetProperty("failedCount").GetInt32().ShouldBe(1);
    }

    [Fact(DisplayName = "When the Admin role grant is removed, set file type upload limits still returns Ok.")]
    public async Task SetLimits_AdminWithoutRoleGrant_Returns200()
    {
        // Arrange
        await ResetStateAsync();
        await using var suspension = await SuspendAdminSystemSettingsGrantAsync();
        var session = await AdminSessionAsync("limits-admin@polybucket.test");
        using var client = session.Client;

        // Act
        var response = await client.PostAsJsonAsync("/api/system-settings/file-settings/upload-limits", new { applyToAll = true, maxPerUpload = 3 });

        // Assert
        response.StatusCode.ShouldBe(HttpStatusCode.OK);
    }
}
