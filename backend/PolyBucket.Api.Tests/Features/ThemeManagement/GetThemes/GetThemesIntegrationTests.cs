using System.Net;
using System.Net.Http.Json;
using PolyBucket.Api.Features.ThemeManagement.GetThemes.Http;
using PolyBucket.Api.Tests.Features.ThemeManagement;
using Shouldly;

namespace PolyBucket.Api.Tests.Features.ThemeManagement.GetThemes;

[Collection("TestCollection")]
public class GetThemesIntegrationTests : ThemeManagementIntegrationTest
{
    public GetThemesIntegrationTests(TestCollectionFixture testFixture) : base(testFixture)
    {
    }

    [Fact(DisplayName = "When the caller is anonymous, GET themes returns Unauthorized.")]
    public async Task GetThemes_Anonymous_ReturnsUnauthorized()
    {
        // Arrange
        await ResetStateAsync();
        using var client = Factory.CreateClient();

        // Act
        var response = await client.GetAsync(ThemesUrl);

        // Assert
        response.StatusCode.ShouldBe(HttpStatusCode.Unauthorized);
    }

    [Fact(DisplayName = "When the caller lacks system settings, GET themes returns Forbidden.")]
    public async Task GetThemes_User_ReturnsForbidden()
    {
        // Arrange
        await ResetStateAsync();
        using var client = await UserClient("theme-list-user@test.com");

        // Act
        var response = await client.GetAsync(ThemesUrl);

        // Assert
        response.StatusCode.ShouldBe(HttpStatusCode.Forbidden);
    }

    [Fact(DisplayName = "When the caller has system settings, GET themes returns Ok.")]
    public async Task GetThemes_SystemSettingsRole_ReturnsOk()
    {
        // Arrange
        await ResetStateAsync();
        using var client = await ClientWithSystemSettingsPermission("theme-list-settings@test.com");

        // Act
        var response = await client.GetAsync(ThemesUrl);

        // Assert
        response.StatusCode.ShouldBe(HttpStatusCode.OK);
        var body = await response.Content.ReadFromJsonAsync<ThemeListResponse>(JsonOptions);
        body.ShouldNotBeNull();
        body.Themes.ShouldBeEmpty();
        body.ActiveTheme.ShouldBeNull();
    }

    [Fact(DisplayName = "When an admin lists an empty store, GET themes returns an empty list and a null active theme.")]
    public async Task GetThemes_AdminEmpty_ReturnsEmptyList()
    {
        // Arrange
        await ResetStateAsync();
        using var client = await AdminClient("theme-list-empty@test.com");

        // Act
        var response = await client.GetAsync(ThemesUrl);

        // Assert
        response.StatusCode.ShouldBe(HttpStatusCode.OK);
        var body = await response.Content.ReadFromJsonAsync<ThemeListResponse>(JsonOptions);
        body.ShouldNotBeNull();
        body.Themes.ShouldBeEmpty();
        body.ActiveTheme.ShouldBeNull();
    }

    [Fact(DisplayName = "When themes exist, GET themes returns them in name order and includes the active theme.")]
    public async Task GetThemes_Admin_ReturnsNameOrderAndActiveTheme()
    {
        // Arrange
        await ResetStateAsync();
        await SeedThemeAsync("Zed", isDefault: false, isActive: false, primary: "#222222");
        var alpha = await SeedThemeAsync("Alpha", isDefault: true, isActive: true, primary: "#111111");
        using var client = await AdminClient("theme-list-order@test.com");

        // Act
        var response = await client.GetAsync(ThemesUrl);

        // Assert
        response.StatusCode.ShouldBe(HttpStatusCode.OK);
        var body = await response.Content.ReadFromJsonAsync<ThemeListResponse>(JsonOptions);
        body.ShouldNotBeNull();
        body.Themes.Select(theme => theme.Name).ShouldBe(new[] { "Alpha", "Zed" });
        body.ActiveTheme.ShouldNotBeNull();
        body.ActiveTheme.Id.ShouldBe(alpha.Id);
        body.ActiveTheme.Name.ShouldBe("Alpha");
        body.ActiveTheme.IsActive.ShouldBeTrue();
        body.ActiveTheme.Colors.Primary.ShouldBe("#111111");
    }

    [Fact(DisplayName = "When the site is private, an anonymous GET themes returns Unauthorized with the site access marker.")]
    public async Task GetThemes_PrivateSiteAnonymous_ReturnsUnauthorized()
    {
        // Arrange
        await ResetStateAsync();
        await SeedThemeAsync("Ocean", isDefault: true, isActive: true);
        await SetAllowPublicBrowsingAsync(false);
        using var client = Factory.CreateClient();

        // Act
        var response = await client.GetAsync(ThemesUrl);

        // Assert
        AssertPrivateSiteDenied(response);
    }

    [Fact(DisplayName = "When the site is private, a caller with system settings still gets Ok.")]
    public async Task GetThemes_PrivateSiteSystemSettings_ReturnsOk()
    {
        // Arrange
        await ResetStateAsync();
        await SeedThemeAsync("Ocean", isDefault: true, isActive: true);
        await SetAllowPublicBrowsingAsync(false);
        using var client = await ClientWithSystemSettingsPermission("theme-list-private@test.com");

        // Act
        var response = await client.GetAsync(ThemesUrl);

        // Assert
        response.StatusCode.ShouldBe(HttpStatusCode.OK);
        var body = await response.Content.ReadFromJsonAsync<ThemeListResponse>(JsonOptions);
        body.ShouldNotBeNull();
        body.Themes.Count.ShouldBe(1);
        body.ActiveTheme.ShouldNotBeNull();
        body.ActiveTheme.Name.ShouldBe("Ocean");
    }
}
