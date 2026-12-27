using System.Net;
using System.Net.Http.Json;
using Microsoft.EntityFrameworkCore;
using Shouldly;

namespace PolyBucket.Api.Tests.Features.SystemSettings.DeleteAllFileSettings;

[Collection("TestCollection")]
public class DeleteAllFileSettingsIntegrationTests : SystemSettingsHostTest
{
    public DeleteAllFileSettingsIntegrationTests(TestCollectionFixture testFixture) : base(testFixture)
    {
    }

    [Fact(DisplayName = "When the caller is anonymous, delete all file settings returns Unauthorized.")]
    public async Task DeleteAll_Anonymous_Returns401()
    {
        // Arrange
        await ResetStateAsync();
        using var client = AnonymousClient();

        // Act
        var response = await SendAsync(client, "secret");

        // Assert
        response.StatusCode.ShouldBe(HttpStatusCode.Unauthorized);
    }

    [Fact(DisplayName = "When the bearer token is invalid, delete all file settings returns Unauthorized.")]
    public async Task DeleteAll_InvalidBearer_Returns401()
    {
        // Arrange
        await ResetStateAsync();
        using var client = InvalidBearerClient();

        // Act
        var response = await SendAsync(client, "secret");

        // Assert
        response.StatusCode.ShouldBe(HttpStatusCode.Unauthorized);
    }

    [Fact(DisplayName = "When the signed-in user lacks system settings, delete all file settings returns Forbidden.")]
    public async Task DeleteAll_User_Returns403()
    {
        // Arrange
        await ResetStateAsync();
        using var client = await UserClientAsync("delete-file-user@polybucket.test");

        // Act
        var response = await SendAsync(client, "secret");

        // Assert
        response.StatusCode.ShouldBe(HttpStatusCode.Forbidden);
    }

    [Fact(DisplayName = "When the admin password is empty, delete all file settings returns BadRequest.")]
    public async Task DeleteAll_EmptyPassword_Returns400()
    {
        // Arrange
        await ResetStateAsync();
        using var client = await PermissionClientAsync("delete-file-empty@polybucket.test");

        // Act
        var response = await SendAsync(client, string.Empty);

        // Assert
        response.StatusCode.ShouldBe(HttpStatusCode.BadRequest);
    }

    [Fact(DisplayName = "When the admin password is wrong, delete all file settings returns Unauthorized and preserves rows.")]
    public async Task DeleteAll_WrongPassword_Returns401AndPreservesRows()
    {
        // Arrange
        await ResetStateAsync();
        await SeedSetupAsync(setup => setup.AllowedFileTypes = ".stl");
        using var client = await PermissionClientAsync("delete-file-wrong@polybucket.test");
        var beforeCount = await DbContext.FileTypeSettings.CountAsync(item => item.DeletedAt == null);

        // Act
        var response = await SendAsync(client, "wrong-password");

        // Assert
        response.StatusCode.ShouldBe(HttpStatusCode.Unauthorized);
        DbContext.ChangeTracker.Clear();
        (await DbContext.FileTypeSettings.CountAsync(item => item.DeletedAt == null)).ShouldBe(beforeCount);
    }

    [Fact(DisplayName = "When no file types remain, delete all file settings returns Ok and a zero count.")]
    public async Task DeleteAll_NoRows_ReturnsZero()
    {
        // Arrange
        await ResetStateAsync();
        await SeedSetupAsync();
        await ClearFileTypesAsync();
        using var client = await PermissionClientAsync("delete-file-zero@polybucket.test");

        // Act
        var response = await SendAsync(client, SystemSettingsIntegrationSupport.Password);

        // Assert
        response.StatusCode.ShouldBe(HttpStatusCode.OK);
        (await ReadJsonAsync(response)).GetProperty("deletedCount").GetInt32().ShouldBe(0);
    }

    [Fact(DisplayName = "When file types exist, delete all file settings removes them and syncs AllowedFileTypes.")]
    public async Task DeleteAll_Rows_DeletesAndSyncs()
    {
        // Arrange
        await ResetStateAsync();
        await SeedSetupAsync(setup => setup.AllowedFileTypes = ".stl");
        using var client = await PermissionClientAsync("delete-file-rows@polybucket.test");

        // Act
        var response = await SendAsync(client, SystemSettingsIntegrationSupport.Password);

        // Assert
        response.StatusCode.ShouldBe(HttpStatusCode.OK);
        var body = await ReadJsonAsync(response);
        body.GetProperty("success").GetBoolean().ShouldBeTrue();
        body.GetProperty("deletedCount").GetInt32().ShouldBeGreaterThan(0);
        DbContext.ChangeTracker.Clear();
        (await DbContext.FileTypeSettings.CountAsync(item => item.DeletedAt == null)).ShouldBe(0);
        var setup = await DbContext.SystemSetups.AsNoTracking().SingleAsync();
        setup.AllowedFileTypes.ShouldBe(string.Empty);
    }

    [Fact(DisplayName = "When AllowedFileTypes sync fails, delete all file settings still returns success.")]
    public async Task DeleteAll_SyncFailure_StillSucceeds()
    {
        // Arrange
        await ResetStateAsync();
        using var client = await PermissionClientAsync("delete-file-sync@polybucket.test");

        // Act
        var response = await SendAsync(client, SystemSettingsIntegrationSupport.Password);

        // Assert
        response.StatusCode.ShouldBe(HttpStatusCode.OK);
        (await ReadJsonAsync(response)).GetProperty("success").GetBoolean().ShouldBeTrue();
        DbContext.ChangeTracker.Clear();
        (await DbContext.SystemSetups.AnyAsync()).ShouldBeFalse();
        (await DbContext.FileTypeSettings.CountAsync(item => item.DeletedAt == null)).ShouldBe(0);
    }

    [Fact(DisplayName = "When the Admin role grant is removed, delete all file settings still returns Ok.")]
    public async Task DeleteAll_AdminWithoutRoleGrant_Returns200()
    {
        // Arrange
        await ResetStateAsync();
        await ClearFileTypesAsync();
        await using var suspension = await SuspendAdminSystemSettingsGrantAsync();
        var session = await AdminSessionAsync("delete-file-admin@polybucket.test");
        using var client = session.Client;

        // Act
        var response = await SendAsync(client, SystemSettingsIntegrationSupport.Password);

        // Assert
        response.StatusCode.ShouldBe(HttpStatusCode.OK);
    }

    private static Task<HttpResponseMessage> SendAsync(HttpClient client, string adminPassword)
    {
        return client.SendAsync(new HttpRequestMessage(HttpMethod.Delete, "/api/system-settings/file-settings/delete-all")
        {
            Content = JsonContent.Create(new { adminPassword })
        });
    }
}
