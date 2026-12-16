using System.Net;
using Shouldly;

namespace PolyBucket.Api.Tests.Features.SystemSettings.GetFileSettings;

[Collection("TestCollection")]
public class GetFileSettingsIntegrationTests : SystemSettingsHostTest
{
    public GetFileSettingsIntegrationTests(TestCollectionFixture testFixture) : base(testFixture)
    {
    }

    [Fact(DisplayName = "When the caller is anonymous, GET file settings returns Unauthorized.")]
    public async Task GetFileSettings_Anonymous_Returns401()
    {
        // Arrange
        await ResetStateAsync();
        using var client = AnonymousClient();

        // Act
        var response = await client.GetAsync("/api/system-settings/file-settings");

        // Assert
        response.StatusCode.ShouldBe(HttpStatusCode.Unauthorized);
    }

    [Fact(DisplayName = "When the bearer token is invalid, GET file settings returns Unauthorized.")]
    public async Task GetFileSettings_InvalidBearer_Returns401()
    {
        // Arrange
        await ResetStateAsync();
        using var client = InvalidBearerClient();

        // Act
        var response = await client.GetAsync("/api/system-settings/file-settings");

        // Assert
        response.StatusCode.ShouldBe(HttpStatusCode.Unauthorized);
    }

    [Fact(DisplayName = "When the signed-in user lacks system settings, GET file settings returns Forbidden.")]
    public async Task GetFileSettings_User_Returns403()
    {
        // Arrange
        await ResetStateAsync();
        using var client = await UserClientAsync("file-settings-user@polybucket.test");

        // Act
        var response = await client.GetAsync("/api/system-settings/file-settings");

        // Assert
        response.StatusCode.ShouldBe(HttpStatusCode.Forbidden);
    }

    [Fact(DisplayName = "When the caller has system settings, GET file settings returns Ok.")]
    public async Task GetFileSettings_Permission_Returns200()
    {
        // Arrange
        await ResetStateAsync();
        using var client = await PermissionClientAsync("file-settings-perm@polybucket.test");

        // Act
        var response = await client.GetAsync("/api/system-settings/file-settings");

        // Assert
        response.StatusCode.ShouldBe(HttpStatusCode.OK);
        var body = await ReadJsonAsync(response);
        body.GetProperty("success").GetBoolean().ShouldBeTrue();
        body.GetProperty("totalCount").GetInt32().ShouldBeGreaterThan(0);
    }

    [Fact(DisplayName = "When the Admin role grant is removed, GET file settings still returns Ok.")]
    public async Task GetFileSettings_AdminWithoutRoleGrant_Returns200()
    {
        // Arrange
        await ResetStateAsync();
        await using var suspension = await SuspendAdminSystemSettingsGrantAsync();
        var session = await AdminSessionAsync("file-settings-admin@polybucket.test");
        using var client = session.Client;

        // Act
        var response = await client.GetAsync("/api/system-settings/file-settings");

        // Assert
        response.StatusCode.ShouldBe(HttpStatusCode.OK);
    }

    [Fact(DisplayName = "When page or page size is out of range, GET file settings returns BadRequest.")]
    public async Task GetFileSettings_InvalidPaging_Returns400()
    {
        // Arrange
        await ResetStateAsync();
        using var client = await PermissionClientAsync("file-settings-page@polybucket.test");

        // Act
        var page = await client.GetAsync("/api/system-settings/file-settings?page=0");
        var zeroSize = await client.GetAsync("/api/system-settings/file-settings?pageSize=0");
        var largeSize = await client.GetAsync("/api/system-settings/file-settings?pageSize=101");

        // Assert
        page.StatusCode.ShouldBe(HttpStatusCode.BadRequest);
        zeroSize.StatusCode.ShouldBe(HttpStatusCode.BadRequest);
        largeSize.StatusCode.ShouldBe(HttpStatusCode.BadRequest);
    }

    [Fact(DisplayName = "When page size is 1 or 100, GET file settings returns Ok.")]
    public async Task GetFileSettings_BoundaryPageSize_Returns200()
    {
        // Arrange
        await ResetStateAsync();
        using var client = await PermissionClientAsync("file-settings-bounds@polybucket.test");

        // Act
        var one = await client.GetAsync("/api/system-settings/file-settings?pageSize=1");
        var hundred = await client.GetAsync("/api/system-settings/file-settings?pageSize=100");

        // Assert
        one.StatusCode.ShouldBe(HttpStatusCode.OK);
        (await ReadJsonAsync(one)).GetProperty("fileTypes").GetArrayLength().ShouldBe(1);
        hundred.StatusCode.ShouldBe(HttpStatusCode.OK);
    }

    [Fact(DisplayName = "When the catalog is empty, GET file settings returns an empty page.")]
    public async Task GetFileSettings_EmptyCatalog_ReturnsEmptyPage()
    {
        // Arrange
        await ResetStateAsync();
        await ClearFileTypesAsync();
        using var client = await PermissionClientAsync("file-settings-empty@polybucket.test");

        // Act
        var response = await client.GetAsync("/api/system-settings/file-settings");

        // Assert
        response.StatusCode.ShouldBe(HttpStatusCode.OK);
        var body = await ReadJsonAsync(response);
        body.GetProperty("totalCount").GetInt32().ShouldBe(0);
        body.GetProperty("fileTypes").GetArrayLength().ShouldBe(0);
    }

    [Fact(DisplayName = "When a search term and category are set, GET file settings returns only matching rows.")]
    public async Task GetFileSettings_SearchAndCategory_ReturnsMatches()
    {
        // Arrange
        await ResetStateAsync();
        await AddFileTypeAsync(".uniqext", "Archive", enabled: true);
        using var client = await PermissionClientAsync("file-settings-search@polybucket.test");

        // Act
        var search = await client.GetAsync("/api/system-settings/file-settings?searchTerm=uniqext");
        var category = await client.GetAsync("/api/system-settings/file-settings?category=Archive");

        // Assert
        search.StatusCode.ShouldBe(HttpStatusCode.OK);
        var searchBody = await ReadJsonAsync(search);
        searchBody.GetProperty("totalCount").GetInt32().ShouldBe(1);
        searchBody.GetProperty("fileTypes")[0].GetProperty("fileExtension").GetString().ShouldBe(".uniqext");
        category.StatusCode.ShouldBe(HttpStatusCode.OK);
        var categoryBody = await ReadJsonAsync(category);
        categoryBody.GetProperty("totalCount").GetInt32().ShouldBe(1);
        categoryBody.GetProperty("fileTypes")[0].GetProperty("category").GetString().ShouldBe("Archive");
    }

    [Fact(DisplayName = "When the site is private, an anonymous GET file settings returns Unauthorized with the site access marker.")]
    public async Task GetFileSettings_PrivateSiteAnonymous_Returns401WithMarker()
    {
        // Arrange
        await ResetStateAsync();
        await SetPrivateSiteAsync();
        using var client = AnonymousClient();

        // Act
        var response = await client.GetAsync("/api/system-settings/file-settings");

        // Assert
        AssertPrivateSiteDenied(response);
    }
}
