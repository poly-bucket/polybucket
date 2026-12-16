using System.Net;
using System.Net.Http.Headers;
using System.Text.Json;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using PolyBucket.Api.Features.ACL.Domain;
using PolyBucket.Api.Features.SystemSettings.Services;
using PolyBucket.Api.Middleware;
using PolyBucket.Database.Entities.ACL;
using PolyBucket.Database.Entities.Models;
using PolyBucket.Database.Entities.SystemSettings;
using PolyBucket.Database.Persistence;
using Shouldly;

namespace PolyBucket.Api.Tests.Features.Authentication;

internal static class AuthHostSupport
{
    public static async Task SetPublicBrowsingAsync(PolyBucketDbContext db, IServiceProvider services, bool allowed)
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

        setup.AllowPublicBrowsing = allowed;
        setup.UpdatedAt = DateTime.UtcNow;
        await db.SaveChangesAsync();
        services.GetRequiredService<ISitePrivacyState>().Invalidate();
    }

    public static async Task EnsureSystemSetupAsync(PolyBucketDbContext db)
    {
        if (await db.SystemSetups.AnyAsync())
        {
            return;
        }

        db.SystemSetups.Add(new SystemSetup
        {
            Id = Guid.NewGuid(),
            AllowUserRegistration = true,
            AllowPublicBrowsing = true,
            CreatedAt = DateTime.UtcNow,
            UpdatedAt = DateTime.UtcNow
        });
        await db.SaveChangesAsync();
    }

    public static void SetBearer(HttpClient client, string token)
    {
        client.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue("Bearer", token);
    }

    public static string ImpersonationToken(Guid subjectUserId, Guid impersonatorId, params string[] roles)
    {
        return TestJwtTokens.Create(subjectUserId.ToString(), impersonatorId.ToString(), roles);
    }

    public static async Task AssertImpersonationBlockedAsync(HttpResponseMessage response)
    {
        response.StatusCode.ShouldBe(HttpStatusCode.Forbidden);
        var body = await response.Content.ReadAsStringAsync();
        body.ShouldContain(ImpersonationGuardMiddleware.BlockedMessage);
    }

    public static void AssertNoPrivateSiteMarker(HttpResponseMessage response)
    {
        response.Headers.Contains(PrivateSiteAccessMiddleware.MarkerHeader).ShouldBeFalse();
    }

    public static async Task<Role> EnsureRoleAsync(PolyBucketDbContext db, string name, int priority)
    {
        var role = await db.Roles.FirstOrDefaultAsync(item => item.Name == name);
        if (role != null)
        {
            return role;
        }

        role = new Role
        {
            Id = Guid.NewGuid(),
            Name = name,
            Description = name,
            IsActive = true,
            IsSystemRole = true,
            CanBeDeleted = false,
            Priority = priority
        };
        db.Roles.Add(role);
        await db.SaveChangesAsync();
        return role;
    }

    public static async Task AssignPrimaryRoleAsync(PolyBucketDbContext db, Guid userId, Role role)
    {
        var user = await db.Users.Include(item => item.UserRoles).FirstAsync(item => item.Id == userId);
        user.UserRoles.Clear();
        user.Role = role;
        user.RoleId = role.Id;
        user.UserRoles.Add(new UserRole { UserId = user.Id, RoleId = role.Id, Role = role });
        await db.SaveChangesAsync();
    }

    public static async Task RemovePermissionAsync(PolyBucketDbContext db, string roleName, string permissionName)
    {
        var rows = await db.RolePermissions
            .Include(row => row.Permission)
            .Include(row => row.Role)
            .Where(row => row.Role.Name == roleName && row.Permission.Name == permissionName)
            .ToListAsync();
        db.RolePermissions.RemoveRange(rows);
        await db.SaveChangesAsync();
    }

    public static async Task UpsertSettingAsync(PolyBucketDbContext db, string key, string value)
    {
        var setting = await db.SystemSettings.FirstOrDefaultAsync(item => item.Key == key);
        if (setting == null)
        {
            db.SystemSettings.Add(new SystemSetting { Key = key, Value = value });
        }
        else
        {
            setting.Value = value;
        }

        await db.SaveChangesAsync();
    }

    public static async Task<string> ReadMessageAsync(HttpResponseMessage response)
    {
        var json = await response.Content.ReadAsStringAsync();
        if (string.IsNullOrWhiteSpace(json))
        {
            return string.Empty;
        }

        using var document = JsonDocument.Parse(json);
        if (document.RootElement.TryGetProperty("message", out var message))
        {
            return message.GetString() ?? string.Empty;
        }

        return json;
    }
}
