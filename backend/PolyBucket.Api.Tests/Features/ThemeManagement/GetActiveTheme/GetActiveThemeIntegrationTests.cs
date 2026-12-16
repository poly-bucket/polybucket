using System.Net;
using System.Net.Http.Json;
using PolyBucket.Api.Features.ThemeManagement.GetActiveTheme.Http;
using PolyBucket.Api.Tests.Features.ThemeManagement;
using Shouldly;

namespace PolyBucket.Api.Tests.Features.ThemeManagement.GetActiveTheme;

[Collection("TestCollection")]
public class GetActiveThemeIntegrationTests : ThemeManagementIntegrationTest
{
    public GetActiveThemeIntegrationTests(TestCollectionFixture testFixture) : base(testFixture)
    {
    }

    [Fact(DisplayName = "When no themes exist, GET active theme returns Not Found.")]
    public async Task GetActiveTheme_Empty_ReturnsNotFound()
    {
        // Arrange
        await ResetStateAsync();
        using var client = Factory.CreateClient();

        // Act
        var response = await client.GetAsync(ActiveThemeUrl);

        // Assert
        response.StatusCode.ShouldBe(HttpStatusCode.NotFound);
        var text = await response.Content.ReadAsStringAsync();
        text.ShouldContain("No active theme found");
    }

    [Fact(DisplayName = "When every theme is inactive, GET active theme returns Not Found.")]
    public async Task GetActiveTheme_InactiveOnly_ReturnsNotFound()
    {
        // Arrange
        await ResetStateAsync();
        await SeedThemeAsync("Dormant", isDefault: true, isActive: false);
        using var client = Factory.CreateClient();

        // Act
        var response = await client.GetAsync(ActiveThemeUrl);

        // Assert
        response.StatusCode.ShouldBe(HttpStatusCode.NotFound);
        var text = await response.Content.ReadAsStringAsync();
        text.ShouldContain("No active theme found");
    }

    [Fact(DisplayName = "When the site is public, an anonymous GET active theme returns the active theme.")]
    public async Task GetActiveTheme_PublicAnonymous_ReturnsOk()
    {
        // Arrange
        await ResetStateAsync();
        var theme = await SeedThemeAsync("Ocean", isDefault: true, isActive: true, description: "Shore");
        using var client = Factory.CreateClient();

        // Act
        var response = await client.GetAsync(ActiveThemeUrl);

        // Assert
        response.StatusCode.ShouldBe(HttpStatusCode.OK);
        var body = await response.Content.ReadFromJsonAsync<ThemeDto>(JsonOptions);
        body.ShouldNotBeNull();
        body.Id.ShouldBe(theme.Id);
        body.Name.ShouldBe("Ocean");
        body.Description.ShouldBe("Shore");
        body.IsDefault.ShouldBeTrue();
        body.IsActive.ShouldBeTrue();
        body.Colors.Primary.ShouldBe("#111111");
        body.Colors.PrimaryLight.ShouldBe("#222222");
        body.Colors.PrimaryDark.ShouldBe("#333333");
        body.Colors.Secondary.ShouldBe("#444444");
        body.Colors.SecondaryLight.ShouldBe("#555555");
        body.Colors.SecondaryDark.ShouldBe("#666666");
        body.Colors.Accent.ShouldBe("#777777");
        body.Colors.AccentLight.ShouldBe("#888888");
        body.Colors.AccentDark.ShouldBe("#999999");
        body.Colors.BackgroundPrimary.ShouldBe("#aaaaaa");
        body.Colors.BackgroundSecondary.ShouldBe("#bbbbbb");
        body.Colors.BackgroundTertiary.ShouldBe("#cccccc");
    }

    [Fact(DisplayName = "When the site is private, an anonymous GET active theme returns Unauthorized with the site access marker.")]
    public async Task GetActiveTheme_PrivateSiteAnonymous_ReturnsUnauthorized()
    {
        // Arrange
        await ResetStateAsync();
        await SeedThemeAsync("Ocean", isDefault: true, isActive: true);
        await SetAllowPublicBrowsingAsync(false);
        using var client = Factory.CreateClient();

        // Act
        var response = await client.GetAsync(ActiveThemeUrl);

        // Assert
        AssertPrivateSiteDenied(response);
    }

    [Fact(DisplayName = "When the site is private, an authenticated GET active theme returns Ok.")]
    public async Task GetActiveTheme_PrivateSiteUser_ReturnsOk()
    {
        // Arrange
        await ResetStateAsync();
        await SeedThemeAsync("Ocean", isDefault: true, isActive: true);
        await SetAllowPublicBrowsingAsync(false);
        using var client = await UserClient("theme-active-private@test.com");

        // Act
        var response = await client.GetAsync(ActiveThemeUrl);

        // Assert
        response.StatusCode.ShouldBe(HttpStatusCode.OK);
        var body = await response.Content.ReadFromJsonAsync<ThemeDto>(JsonOptions);
        body.ShouldNotBeNull();
        body.Name.ShouldBe("Ocean");
        body.IsActive.ShouldBeTrue();
    }
}
