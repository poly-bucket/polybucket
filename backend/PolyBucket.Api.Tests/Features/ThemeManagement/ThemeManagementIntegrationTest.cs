using System.Net;
using System.Net.Http.Headers;
using System.Text.Json;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using PolyBucket.Api.Features.ACL.Domain;
using PolyBucket.Api.Features.SystemSettings.Services;
using PolyBucket.Api.Middleware;
using PolyBucket.Api.Tests;
using PolyBucket.Api.Tests.Features.ACL;
using PolyBucket.Database.Entities.SystemSettings;
using PolyBucket.Database.Entities.Themes;
using Shouldly;

namespace PolyBucket.Api.Tests.Features.ThemeManagement;

public abstract class ThemeManagementIntegrationTest : BaseIntegrationTest
{
    protected const string Password = "TestPassword123!";
    protected const string ThemesUrl = "/api/theme-management/themes";
    protected const string ActiveThemeUrl = "/api/theme-management/active-theme";

    protected static readonly JsonSerializerOptions JsonOptions = new()
    {
        PropertyNameCaseInsensitive = true
    };

    protected ThemeManagementIntegrationTest(TestCollectionFixture testFixture) : base(testFixture)
    {
    }

    protected static string ActivateUrl(int themeId) => $"{ThemesUrl}/{themeId}/activate";

    protected async Task<HttpClient> AdminClient(string email)
    {
        var user = await CreateTestUser(email, Password);
        var role = await AclIntegrationUsers.RequireRole(DbContext, "Admin");
        await AclIntegrationUsers.SetPrimaryRole(DbContext, user.Id, role.Id);
        return await AuthorizedClient(email);
    }

    protected async Task<HttpClient> UserClient(string email)
    {
        var user = await CreateTestUser(email, Password);
        var role = await AclIntegrationUsers.RequireRole(DbContext, "User");
        await AclIntegrationUsers.SetPrimaryRole(DbContext, user.Id, role.Id);
        return await AuthorizedClient(email);
    }

    protected async Task<HttpClient> ClientWithSystemSettingsPermission(string email)
    {
        var user = await CreateTestUser(email, Password);
        var role = await AclIntegrationUsers.AddRole(DbContext, ($"Thm{Guid.NewGuid():N}")[..12], 40);
        await AclIntegrationUsers.Grant(DbContext, role.Id, PermissionConstants.ADMIN_SYSTEM_SETTINGS);
        await AclIntegrationUsers.SetPrimaryRole(DbContext, user.Id, role.Id);
        return await AuthorizedClient(email);
    }

    protected async Task<Theme> SeedThemeAsync(
        string name,
        bool isDefault,
        bool isActive,
        string primary = "#111111",
        string? description = null)
    {
        var theme = new Theme
        {
            Name = name,
            Description = description,
            IsDefault = isDefault,
            IsActive = isActive,
            CreatedAt = DateTime.UtcNow,
            UpdatedAt = DateTime.UtcNow,
            Colors = SampleColors(primary)
        };
        DbContext.Themes.Add(theme);
        await DbContext.SaveChangesAsync();
        return theme;
    }

    protected async Task<Theme> ReloadThemeAsync(string name)
    {
        DbContext.ChangeTracker.Clear();
        return await DbContext.Themes.Include(theme => theme.Colors).AsNoTracking().SingleAsync(theme => theme.Name == name);
    }

    protected async Task<int> CountThemesAsync()
    {
        DbContext.ChangeTracker.Clear();
        return await DbContext.Themes.CountAsync();
    }

    protected static object CreateThemeBody(
        string name,
        bool isDefault = false,
        string? description = null,
        string primary = "#111111") => new
    {
        name,
        description,
        isDefault,
        colors = new
        {
            primary,
            primaryLight = "#222222",
            primaryDark = "#333333",
            secondary = "#444444",
            secondaryLight = "#555555",
            secondaryDark = "#666666",
            accent = "#777777",
            accentLight = "#888888",
            accentDark = "#999999",
            backgroundPrimary = "#aaaaaa",
            backgroundSecondary = "#bbbbbb",
            backgroundTertiary = "#cccccc"
        }
    };

    protected async Task SetAllowPublicBrowsingAsync(bool allowed)
    {
        if (!await DbContext.SystemSetups.AnyAsync())
        {
            DbContext.SystemSetups.Add(new SystemSetup
            {
                Id = Guid.NewGuid(),
                AllowPublicBrowsing = allowed,
                CreatedAt = DateTime.UtcNow,
                UpdatedAt = DateTime.UtcNow
            });
        }
        else
        {
            var setup = await DbContext.SystemSetups.FirstAsync();
            setup.AllowPublicBrowsing = allowed;
            setup.UpdatedAt = DateTime.UtcNow;
        }

        await DbContext.SaveChangesAsync();
        ServiceScope.ServiceProvider.GetRequiredService<ISitePrivacyState>().Invalidate();
    }

    protected static void AssertPrivateSiteDenied(HttpResponseMessage response)
    {
        response.StatusCode.ShouldBe(HttpStatusCode.Unauthorized);
        response.Headers.GetValues(PrivateSiteAccessMiddleware.MarkerHeader).Single()
            .ShouldBe(PrivateSiteAccessMiddleware.MarkerValue);
    }

    private async Task<HttpClient> AuthorizedClient(string email)
    {
        var client = Factory.CreateClient();
        var token = await GetAuthTokenWithClient(client, email, Password);
        client.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue("Bearer", token);
        return client;
    }

    private static ThemeColors SampleColors(string primary) => new()
    {
        Primary = primary,
        PrimaryLight = "#222222",
        PrimaryDark = "#333333",
        Secondary = "#444444",
        SecondaryLight = "#555555",
        SecondaryDark = "#666666",
        Accent = "#777777",
        AccentLight = "#888888",
        AccentDark = "#999999",
        BackgroundPrimary = "#aaaaaa",
        BackgroundSecondary = "#bbbbbb",
        BackgroundTertiary = "#cccccc"
    };
}
