using System.Net;
using System.Net.Http.Headers;
using System.Net.Http.Json;
using System.Text;
using System.Text.Json;
using Shouldly;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using PolyBucket.Api.Features.ACL.Domain;
using PolyBucket.Api.Features.SystemSettings.Services;
using PolyBucket.Api.Middleware;
using PolyBucket.Api.Tests.Factories;
using PolyBucket.Api.Tests.Features.ACL;
using PolyBucket.Api.Tests.Features.Authentication;

namespace PolyBucket.Api.Tests.Features.SystemSettings;

internal static class SystemSettingsIntegrationSupport
{
    public const string Password = "TestPassword123!";

    public static async Task<SystemSetup> SeedSetupAsync(
        PolyBucketDbContext db,
        IServiceProvider services,
        Action<SystemSetup>? configure = null)
    {
        var setup = await db.SystemSetups.FirstOrDefaultAsync();
        if (setup == null)
        {
            setup = new SystemSetup
            {
                Id = Guid.NewGuid(),
                CreatedAt = DateTime.UtcNow,
                UpdatedAt = DateTime.UtcNow
            };
            db.SystemSetups.Add(setup);
        }

        configure?.Invoke(setup);
        setup.UpdatedAt = DateTime.UtcNow;
        await db.SaveChangesAsync();
        services.GetRequiredService<ISitePrivacyState>().Invalidate();
        db.ChangeTracker.Clear();
        return setup;
    }

    public static async Task SetPrivateSiteAsync(PolyBucketDbContext db, IServiceProvider services)
    {
        await SeedSetupAsync(db, services, setup => setup.AllowPublicBrowsing = false);
    }

    public static async Task<User> CreateUserAsync(TestUserFactory users, string email)
    {
        return await users.CreateTestUser(email, Password);
    }

    public static async Task<HttpClient> UserClientAsync(
        PolyBucketDbContext db,
        TestWebApplicationFactory factory,
        TestUserFactory users,
        string email)
    {
        var user = await CreateUserAsync(users, email);
        var role = await AclIntegrationUsers.RequireRole(db, "User");
        await AclIntegrationUsers.SetPrimaryRole(db, user.Id, role.Id);
        return await AuthorizedClientAsync(factory, email);
    }

    public static async Task<HttpClient> PermissionClientAsync(
        PolyBucketDbContext db,
        TestWebApplicationFactory factory,
        TestUserFactory users,
        string email)
    {
        var user = await CreateUserAsync(users, email);
        var role = await AclIntegrationUsers.AddRole(db, ($"Ss{Guid.NewGuid():N}")[..16], 40);
        await AclIntegrationUsers.Grant(db, role.Id, PermissionConstants.ADMIN_SYSTEM_SETTINGS);
        await AclIntegrationUsers.SetPrimaryRole(db, user.Id, role.Id);
        return await AuthorizedClientAsync(factory, email);
    }

    public static async Task<(User User, HttpClient Client)> AdminSessionAsync(
        PolyBucketDbContext db,
        TestWebApplicationFactory factory,
        TestUserFactory users,
        string email)
    {
        var user = await CreateUserAsync(users, email);
        var role = await AclIntegrationUsers.RequireRole(db, "Admin");
        await AclIntegrationUsers.SetPrimaryRole(db, user.Id, role.Id);
        var client = await AuthorizedClientAsync(factory, email);
        return (user, client);
    }

    public static async Task<IAsyncDisposable> SuspendAdminSystemSettingsGrantAsync(PolyBucketDbContext db)
    {
        var role = await AclIntegrationUsers.RequireRole(db, "Admin");
        var permission = await AclIntegrationUsers.EnsurePermission(db, PermissionConstants.ADMIN_SYSTEM_SETTINGS);
        var grant = await db.RolePermissions.FirstOrDefaultAsync(row => row.RoleId == role.Id && row.PermissionId == permission.Id);
        var wasGranted = grant?.IsGranted ?? false;
        if (grant != null && grant.IsGranted)
        {
            grant.IsGranted = false;
            await db.SaveChangesAsync();
        }

        db.ChangeTracker.Clear();
        return new GrantRestoration(db, grant?.Id, wasGranted);
    }

    public static async Task<FileTypeSettings> AddFileTypeAsync(
        PolyBucketDbContext db,
        string extension,
        string category,
        bool enabled,
        int priority = 50)
    {
        var actorId = await db.Users.Select(user => user.Id).FirstAsync();
        var now = DateTime.UtcNow;
        var row = new FileTypeSettings
        {
            Id = Guid.NewGuid(),
            FileExtension = extension,
            Enabled = enabled,
            MaxFileSizeBytes = 1024 * 1024,
            MaxPerUpload = 5,
            DisplayName = extension,
            Description = category,
            MimeType = "application/octet-stream",
            Category = category,
            Priority = priority,
            CreatedAt = now,
            CreatedById = actorId,
            UpdatedAt = now,
            UpdatedById = actorId
        };
        db.FileTypeSettings.Add(row);
        await db.SaveChangesAsync();
        db.ChangeTracker.Clear();
        return row;
    }

    public static async Task ClearFileTypesAsync(PolyBucketDbContext db)
    {
        var rows = await db.FileTypeSettings.ToListAsync();
        var now = DateTime.UtcNow;
        foreach (var row in rows)
        {
            row.DeletedAt = now;
        }

        await db.SaveChangesAsync();
        db.ChangeTracker.Clear();
    }

    public static HttpClient AnonymousClient(TestWebApplicationFactory factory) => factory.CreateClient();

    public static HttpClient InvalidBearerClient(TestWebApplicationFactory factory)
    {
        var client = factory.CreateClient();
        client.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue("Bearer", "not-a-jwt");
        return client;
    }

    public static async Task<HttpClient> AuthorizedClientAsync(TestWebApplicationFactory factory, string email)
    {
        var client = factory.CreateClient();
        var token = await LoginAsync(client, email);
        client.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue("Bearer", token);
        return client;
    }

    public static StringContent Json(string json) => new(json, Encoding.UTF8, "application/json");

    public static void AssertPrivateSiteDenied(HttpResponseMessage response)
    {
        response.StatusCode.ShouldBe(HttpStatusCode.Unauthorized);
        response.Headers.GetValues(PrivateSiteAccessMiddleware.MarkerHeader).Single()
            .ShouldBe(PrivateSiteAccessMiddleware.MarkerValue);
    }

    public static void AssertNoPrivateSiteMarker(HttpResponseMessage response)
    {
        response.Headers.Contains(PrivateSiteAccessMiddleware.MarkerHeader).ShouldBeFalse();
    }

    public static async Task<JsonElement> ReadJsonAsync(HttpResponseMessage response)
    {
        var json = await response.Content.ReadAsStringAsync();
        using var document = JsonDocument.Parse(json);
        return document.RootElement.Clone();
    }

    private static async Task<string> LoginAsync(HttpClient client, string email)
    {
        client.DefaultRequestHeaders.Authorization = null;
        var response = await client.PostAsJsonAsync("/api/auth/login", new
        {
            emailOrUsername = email,
            password = Password
        });
        var json = await response.Content.ReadAsStringAsync();
        if (!response.IsSuccessStatusCode)
        {
            throw new InvalidOperationException($"Login failed for '{email}' with {(int)response.StatusCode}: {json}");
        }

        using var document = JsonDocument.Parse(json);
        if (document.RootElement.TryGetProperty("accessToken", out var accessToken))
        {
            return accessToken.GetString() ?? string.Empty;
        }

        if (document.RootElement.TryGetProperty("token", out var token))
        {
            return token.GetString() ?? string.Empty;
        }

        throw new InvalidOperationException("Login response did not contain an access token.");
    }

    private sealed class GrantRestoration(PolyBucketDbContext db, Guid? grantId, bool wasGranted) : IAsyncDisposable
    {
        public async ValueTask DisposeAsync()
        {
            if (grantId == null)
            {
                return;
            }

            var grant = await db.RolePermissions.FirstOrDefaultAsync(row => row.Id == grantId.Value);
            if (grant == null)
            {
                return;
            }

            grant.IsGranted = wasGranted;
            await db.SaveChangesAsync();
            db.ChangeTracker.Clear();
        }
    }
}

public abstract class SystemSettingsHostTest : BaseIntegrationTest
{
    protected SystemSettingsHostTest(TestCollectionFixture testFixture) : base(testFixture)
    {
    }

    protected HttpClient AnonymousClient() => SystemSettingsIntegrationSupport.AnonymousClient(Factory);

    protected HttpClient InvalidBearerClient() => SystemSettingsIntegrationSupport.InvalidBearerClient(Factory);

    protected Task<HttpClient> UserClientAsync(string email) =>
        SystemSettingsIntegrationSupport.UserClientAsync(DbContext, Factory, UserFactory, email);

    protected Task<HttpClient> PermissionClientAsync(string email) =>
        SystemSettingsIntegrationSupport.PermissionClientAsync(DbContext, Factory, UserFactory, email);

    protected Task<(User User, HttpClient Client)> AdminSessionAsync(string email) =>
        SystemSettingsIntegrationSupport.AdminSessionAsync(DbContext, Factory, UserFactory, email);

    protected Task<IAsyncDisposable> SuspendAdminSystemSettingsGrantAsync() =>
        SystemSettingsIntegrationSupport.SuspendAdminSystemSettingsGrantAsync(DbContext);

    protected Task<SystemSetup> SeedSetupAsync(Action<SystemSetup>? configure = null) =>
        SystemSettingsIntegrationSupport.SeedSetupAsync(DbContext, ServiceScope.ServiceProvider, configure);

    protected Task SetPrivateSiteAsync() =>
        SystemSettingsIntegrationSupport.SetPrivateSiteAsync(DbContext, ServiceScope.ServiceProvider);

    protected Task<FileTypeSettings> AddFileTypeAsync(string extension, string category, bool enabled, int priority = 50) =>
        SystemSettingsIntegrationSupport.AddFileTypeAsync(DbContext, extension, category, enabled, priority);

    protected Task ClearFileTypesAsync() => SystemSettingsIntegrationSupport.ClearFileTypesAsync(DbContext);

    protected static StringContent Json(string json) => SystemSettingsIntegrationSupport.Json(json);

    protected static void AssertPrivateSiteDenied(HttpResponseMessage response) =>
        SystemSettingsIntegrationSupport.AssertPrivateSiteDenied(response);

    protected static void AssertNoPrivateSiteMarker(HttpResponseMessage response) =>
        SystemSettingsIntegrationSupport.AssertNoPrivateSiteMarker(response);

    protected static Task<JsonElement> ReadJsonAsync(HttpResponseMessage response) =>
        SystemSettingsIntegrationSupport.ReadJsonAsync(response);
}
