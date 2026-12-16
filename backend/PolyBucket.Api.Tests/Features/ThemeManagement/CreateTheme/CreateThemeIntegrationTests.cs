using System.Net;
using System.Net.Http.Json;
using System.Text;
using PolyBucket.Api.Features.ThemeManagement.CreateTheme.Http;
using PolyBucket.Api.Tests.Features.ThemeManagement;
using Shouldly;

namespace PolyBucket.Api.Tests.Features.ThemeManagement.CreateTheme;

[Collection("TestCollection")]
public class CreateThemeIntegrationTests : ThemeManagementIntegrationTest
{
    public CreateThemeIntegrationTests(TestCollectionFixture testFixture) : base(testFixture)
    {
    }

    [Fact(DisplayName = "When the caller is anonymous, POST themes returns Unauthorized.")]
    public async Task CreateTheme_Anonymous_ReturnsUnauthorized()
    {
        // Arrange
        await ResetStateAsync();
        using var client = Factory.CreateClient();

        // Act
        var response = await client.PostAsJsonAsync(ThemesUrl, CreateThemeBody("Anon"));

        // Assert
        response.StatusCode.ShouldBe(HttpStatusCode.Unauthorized);
    }

    [Fact(DisplayName = "When the caller has the User role, POST themes returns Forbidden.")]
    public async Task CreateTheme_User_ReturnsForbidden()
    {
        // Arrange
        await ResetStateAsync();
        using var client = await UserClient("theme-create-user@test.com");

        // Act
        var response = await client.PostAsJsonAsync(ThemesUrl, CreateThemeBody("Denied"));

        // Assert
        response.StatusCode.ShouldBe(HttpStatusCode.Forbidden);
    }

    [Fact(DisplayName = "When the caller has system settings but not the Admin role, POST themes returns Forbidden.")]
    public async Task CreateTheme_SystemSettingsRole_ReturnsForbidden()
    {
        // Arrange
        await ResetStateAsync();
        using var client = await ClientWithSystemSettingsPermission("theme-create-settings@test.com");

        // Act
        var response = await client.PostAsJsonAsync(ThemesUrl, CreateThemeBody("Settings"));

        // Assert
        response.StatusCode.ShouldBe(HttpStatusCode.Forbidden);
    }

    [Fact(DisplayName = "When an admin creates the first theme with isDefault false, the row is default and active.")]
    public async Task CreateTheme_Admin_FirstThemeIsDefaultAndActive()
    {
        // Arrange
        await ResetStateAsync();
        using var client = await AdminClient("theme-create-admin@test.com");

        // Act
        var response = await client.PostAsJsonAsync(ThemesUrl, CreateThemeBody("Ocean", isDefault: false, description: "Shore"));

        // Assert
        response.StatusCode.ShouldBe(HttpStatusCode.OK);
        var body = await response.Content.ReadFromJsonAsync<CreateThemeResponse>(JsonOptions);
        body.ShouldNotBeNull();
        body.Success.ShouldBeTrue();
        body.Message.ShouldBe("Theme created successfully.");
        body.Theme.ShouldNotBeNull();
        body.Theme.IsDefault.ShouldBeTrue();
        body.Theme.IsActive.ShouldBeTrue();
        var row = await ReloadThemeAsync("Ocean");
        row.IsDefault.ShouldBeTrue();
        row.IsActive.ShouldBeTrue();
        row.Description.ShouldBe("Shore");
        row.Colors.Primary.ShouldBe("#111111");
    }

    [Fact(DisplayName = "When a second theme is not default, it stays inactive and the first theme stays default and active.")]
    public async Task CreateTheme_SecondThemeNotDefault_KeepsFirstFlags()
    {
        // Arrange
        await ResetStateAsync();
        using var client = await AdminClient("theme-create-second@test.com");
        var first = await client.PostAsJsonAsync(ThemesUrl, CreateThemeBody("First", isDefault: false));
        first.StatusCode.ShouldBe(HttpStatusCode.OK);

        // Act
        var response = await client.PostAsJsonAsync(ThemesUrl, CreateThemeBody("Second", isDefault: false));

        // Assert
        response.StatusCode.ShouldBe(HttpStatusCode.OK);
        var firstRow = await ReloadThemeAsync("First");
        var secondRow = await ReloadThemeAsync("Second");
        firstRow.IsDefault.ShouldBeTrue();
        firstRow.IsActive.ShouldBeTrue();
        secondRow.IsDefault.ShouldBeFalse();
        secondRow.IsActive.ShouldBeFalse();
    }

    [Fact(DisplayName = "When a second theme is default, it becomes the only default and stays inactive.")]
    public async Task CreateTheme_SecondThemeDefault_ReplacesDefaultOnly()
    {
        // Arrange
        await ResetStateAsync();
        using var client = await AdminClient("theme-create-default@test.com");
        var first = await client.PostAsJsonAsync(ThemesUrl, CreateThemeBody("First", isDefault: false));
        first.StatusCode.ShouldBe(HttpStatusCode.OK);

        // Act
        var response = await client.PostAsJsonAsync(ThemesUrl, CreateThemeBody("Second", isDefault: true));

        // Assert
        response.StatusCode.ShouldBe(HttpStatusCode.OK);
        var firstRow = await ReloadThemeAsync("First");
        var secondRow = await ReloadThemeAsync("Second");
        firstRow.IsDefault.ShouldBeFalse();
        firstRow.IsActive.ShouldBeTrue();
        secondRow.IsDefault.ShouldBeTrue();
        secondRow.IsActive.ShouldBeFalse();
    }

    [Fact(DisplayName = "When the name already exists, POST themes returns Bad Request and does not insert.")]
    public async Task CreateTheme_DuplicateName_ReturnsBadRequest()
    {
        // Arrange
        await ResetStateAsync();
        using var client = await AdminClient("theme-create-dup@test.com");
        var created = await client.PostAsJsonAsync(ThemesUrl, CreateThemeBody("Ocean"));
        created.StatusCode.ShouldBe(HttpStatusCode.OK);

        // Act
        var response = await client.PostAsJsonAsync(ThemesUrl, CreateThemeBody("Ocean"));

        // Assert
        response.StatusCode.ShouldBe(HttpStatusCode.BadRequest);
        var body = await response.Content.ReadFromJsonAsync<CreateThemeResponse>(JsonOptions);
        body.ShouldNotBeNull();
        body.Success.ShouldBeFalse();
        body.Message.ShouldBe("A theme with this name already exists.");
        (await CountThemesAsync()).ShouldBe(1);
    }

    [Fact(DisplayName = "When the name differs only by case, POST themes inserts a second row.")]
    public async Task CreateTheme_NameCaseVariant_InsertsSecondRow()
    {
        // Arrange
        await ResetStateAsync();
        using var client = await AdminClient("theme-create-case@test.com");
        var created = await client.PostAsJsonAsync(ThemesUrl, CreateThemeBody("Ocean"));
        created.StatusCode.ShouldBe(HttpStatusCode.OK);

        // Act
        var response = await client.PostAsJsonAsync(ThemesUrl, CreateThemeBody("ocean"));

        // Assert
        response.StatusCode.ShouldBe(HttpStatusCode.OK);
        (await CountThemesAsync()).ShouldBe(2);
    }

    [Fact(DisplayName = "When the body is empty, POST themes returns Bad Request.")]
    public async Task CreateTheme_EmptyBody_ReturnsBadRequest()
    {
        // Arrange
        await ResetStateAsync();
        using var client = await AdminClient("theme-create-empty@test.com");
        using var content = new StringContent(string.Empty, Encoding.UTF8, "application/json");

        // Act
        var response = await client.PostAsync(ThemesUrl, content);

        // Assert
        response.StatusCode.ShouldBe(HttpStatusCode.BadRequest);
    }

    [Fact(DisplayName = "When colors are null, POST themes returns Bad Request.")]
    public async Task CreateTheme_NullColors_ReturnsBadRequest()
    {
        // Arrange
        await ResetStateAsync();
        using var client = await AdminClient("theme-create-null-colors@test.com");

        // Act
        var response = await client.PostAsJsonAsync(ThemesUrl, new { name = "Bare", colors = (object?)null });

        // Assert
        response.StatusCode.ShouldBe(HttpStatusCode.BadRequest);
    }

    [Fact(DisplayName = "When the name is longer than 100 characters, POST themes returns Internal Server Error.")]
    public async Task CreateTheme_NameTooLong_ReturnsInternalServerError()
    {
        // Arrange
        await ResetStateAsync();
        using var client = await AdminClient("theme-create-long-name@test.com");

        // Act
        var response = await client.PostAsJsonAsync(ThemesUrl, CreateThemeBody(new string('a', 101)));

        // Assert
        response.StatusCode.ShouldBe(HttpStatusCode.InternalServerError);
    }

    [Fact(DisplayName = "When the description is longer than 500 characters, POST themes returns Internal Server Error.")]
    public async Task CreateTheme_DescriptionTooLong_ReturnsInternalServerError()
    {
        // Arrange
        await ResetStateAsync();
        using var client = await AdminClient("theme-create-long-description@test.com");

        // Act
        var response = await client.PostAsJsonAsync(
            ThemesUrl,
            CreateThemeBody("LongDescription", description: new string('d', 501)));

        // Assert
        response.StatusCode.ShouldBe(HttpStatusCode.InternalServerError);
    }

    [Fact(DisplayName = "When a color is longer than 7 characters, POST themes returns Internal Server Error.")]
    public async Task CreateTheme_ColorTooLong_ReturnsInternalServerError()
    {
        // Arrange
        await ResetStateAsync();
        using var client = await AdminClient("theme-create-long-color@test.com");

        // Act
        var response = await client.PostAsJsonAsync(ThemesUrl, CreateThemeBody("LongColor", primary: "#11223344"));

        // Assert
        response.StatusCode.ShouldBe(HttpStatusCode.InternalServerError);
    }

    [Fact(DisplayName = "When the site is private, an anonymous POST themes returns Unauthorized with the site access marker.")]
    public async Task CreateTheme_PrivateSiteAnonymous_ReturnsUnauthorized()
    {
        // Arrange
        await ResetStateAsync();
        await SetAllowPublicBrowsingAsync(false);
        using var client = Factory.CreateClient();

        // Act
        var response = await client.PostAsJsonAsync(ThemesUrl, CreateThemeBody("Hidden"));

        // Assert
        AssertPrivateSiteDenied(response);
    }

    [Fact(DisplayName = "When the site is private, an admin POST themes still returns Ok.")]
    public async Task CreateTheme_PrivateSiteAdmin_ReturnsOk()
    {
        // Arrange
        await ResetStateAsync();
        await SetAllowPublicBrowsingAsync(false);
        using var client = await AdminClient("theme-create-private-admin@test.com");

        // Act
        var response = await client.PostAsJsonAsync(ThemesUrl, CreateThemeBody("PrivateOcean", isDefault: false));

        // Assert
        response.StatusCode.ShouldBe(HttpStatusCode.OK);
        var row = await ReloadThemeAsync("PrivateOcean");
        row.IsActive.ShouldBeTrue();
        row.IsDefault.ShouldBeTrue();
    }
}
