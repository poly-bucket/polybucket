using System.Net;
using System.Net.Http.Json;
using PolyBucket.Api.Features.ThemeManagement.SetActiveTheme.Http;
using PolyBucket.Api.Tests.Features.ThemeManagement;
using Shouldly;

namespace PolyBucket.Api.Tests.Features.ThemeManagement.SetActiveTheme;

[Collection("TestCollection")]
public class SetActiveThemeIntegrationTests : ThemeManagementIntegrationTest
{
    public SetActiveThemeIntegrationTests(TestCollectionFixture testFixture) : base(testFixture)
    {
    }

    [Fact(DisplayName = "When the caller is anonymous, POST activate returns Unauthorized.")]
    public async Task SetActiveTheme_Anonymous_ReturnsUnauthorized()
    {
        // Arrange
        await ResetStateAsync();
        var theme = await SeedThemeAsync("Ocean", isDefault: true, isActive: false);
        using var client = Factory.CreateClient();

        // Act
        var response = await client.PostAsync(ActivateUrl(theme.Id), null);

        // Assert
        response.StatusCode.ShouldBe(HttpStatusCode.Unauthorized);
    }

    [Fact(DisplayName = "When a normal user activates a theme, POST activate returns Forbidden.")]
    public async Task SetActiveTheme_User_ReturnsForbidden()
    {
        // Arrange
        await ResetStateAsync();
        var theme = await SeedThemeAsync("Ocean", isDefault: true, isActive: false);
        using var client = await UserClient("theme-activate-denied@test.com");

        // Act
        var response = await client.PostAsync(ActivateUrl(theme.Id), null);

        // Assert
        response.StatusCode.ShouldBe(HttpStatusCode.Forbidden);
    }

    [Fact(DisplayName = "When an admin activates a theme, the new row becomes active and defaults stay unchanged.")]
    public async Task SetActiveTheme_Admin_SwitchesActiveAndKeepsDefault()
    {
        // Arrange
        await ResetStateAsync();
        await SeedThemeAsync("First", isDefault: true, isActive: true);
        var second = await SeedThemeAsync("Second", isDefault: false, isActive: false, primary: "#222222");
        using var client = await AdminClient("theme-activate-user@test.com");

        // Act
        var response = await client.PostAsync(ActivateUrl(second.Id), null);

        // Assert
        response.StatusCode.ShouldBe(HttpStatusCode.OK);
        var body = await response.Content.ReadFromJsonAsync<SetActiveThemeResponse>(JsonOptions);
        body.ShouldNotBeNull();
        body.Success.ShouldBeTrue();
        body.Message.ShouldBe("Theme activated successfully.");
        var firstRow = await ReloadThemeAsync("First");
        var secondRow = await ReloadThemeAsync("Second");
        firstRow.IsActive.ShouldBeFalse();
        firstRow.IsDefault.ShouldBeTrue();
        secondRow.IsActive.ShouldBeTrue();
        secondRow.IsDefault.ShouldBeFalse();
    }

    [Fact(DisplayName = "When the theme id is unknown, POST activate returns Bad Request.")]
    public async Task SetActiveTheme_UnknownId_ReturnsBadRequest()
    {
        // Arrange
        await ResetStateAsync();
        await SeedThemeAsync("Ocean", isDefault: true, isActive: true);
        using var client = await AdminClient("theme-activate-missing@test.com");

        // Act
        var response = await client.PostAsync(ActivateUrl(99999), null);

        // Assert
        await AssertThemeNotFound(response);
    }

    [Fact(DisplayName = "When the theme id is zero, POST activate returns Bad Request.")]
    public async Task SetActiveTheme_ZeroId_ReturnsBadRequest()
    {
        // Arrange
        await ResetStateAsync();
        using var client = await AdminClient("theme-activate-zero@test.com");

        // Act
        var response = await client.PostAsync(ActivateUrl(0), null);

        // Assert
        await AssertThemeNotFound(response);
    }

    [Fact(DisplayName = "When the theme id is negative, POST activate returns Bad Request.")]
    public async Task SetActiveTheme_NegativeId_ReturnsBadRequest()
    {
        // Arrange
        await ResetStateAsync();
        using var client = await AdminClient("theme-activate-negative@test.com");

        // Act
        var response = await client.PostAsync(ActivateUrl(-1), null);

        // Assert
        await AssertThemeNotFound(response);
    }

    [Fact(DisplayName = "When the theme id is not an integer, POST activate returns Bad Request.")]
    public async Task SetActiveTheme_NonIntegerId_ReturnsBadRequest()
    {
        // Arrange
        await ResetStateAsync();
        using var client = await AdminClient("theme-activate-text@test.com");

        // Act
        var response = await client.PostAsync($"{ThemesUrl}/abc/activate", null);

        // Assert
        response.StatusCode.ShouldBe(HttpStatusCode.BadRequest);
    }

    [Fact(DisplayName = "When the theme is already active, POST activate returns Ok and the row stays active.")]
    public async Task SetActiveTheme_AlreadyActive_ReturnsOk()
    {
        // Arrange
        await ResetStateAsync();
        var theme = await SeedThemeAsync("Ocean", isDefault: true, isActive: true);
        using var client = await AdminClient("theme-activate-same@test.com");

        // Act
        var response = await client.PostAsync(ActivateUrl(theme.Id), null);

        // Assert
        response.StatusCode.ShouldBe(HttpStatusCode.OK);
        var body = await response.Content.ReadFromJsonAsync<SetActiveThemeResponse>(JsonOptions);
        body.ShouldNotBeNull();
        body.Success.ShouldBeTrue();
        var row = await ReloadThemeAsync("Ocean");
        row.IsActive.ShouldBeTrue();
        row.IsDefault.ShouldBeTrue();
    }

    [Fact(DisplayName = "When the site is private, an anonymous POST activate returns Unauthorized with the site access marker.")]
    public async Task SetActiveTheme_PrivateSiteAnonymous_ReturnsUnauthorized()
    {
        // Arrange
        await ResetStateAsync();
        var theme = await SeedThemeAsync("Ocean", isDefault: true, isActive: true);
        await SetAllowPublicBrowsingAsync(false);
        using var client = Factory.CreateClient();

        // Act
        var response = await client.PostAsync(ActivateUrl(theme.Id), null);

        // Assert
        AssertPrivateSiteDenied(response);
    }

    [Fact(DisplayName = "When the site is private, an authorized POST activate returns Ok.")]
    public async Task SetActiveTheme_PrivateSiteAdmin_ReturnsOk()
    {
        // Arrange
        await ResetStateAsync();
        var theme = await SeedThemeAsync("Ocean", isDefault: true, isActive: false);
        await SetAllowPublicBrowsingAsync(false);
        using var client = await AdminClient("theme-activate-private@test.com");

        // Act
        var response = await client.PostAsync(ActivateUrl(theme.Id), null);

        // Assert
        response.StatusCode.ShouldBe(HttpStatusCode.OK);
        var row = await ReloadThemeAsync("Ocean");
        row.IsActive.ShouldBeTrue();
    }

    private static async Task AssertThemeNotFound(HttpResponseMessage response)
    {
        response.StatusCode.ShouldBe(HttpStatusCode.BadRequest);
        var body = await response.Content.ReadFromJsonAsync<SetActiveThemeResponse>(JsonOptions);
        body.ShouldNotBeNull();
        body.Success.ShouldBeFalse();
        body.Message.ShouldBe("Theme not found.");
    }
}
