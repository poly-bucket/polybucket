using System.Net.Http.Headers;
using Microsoft.EntityFrameworkCore;
using Shouldly;

namespace PolyBucket.Api.Tests.Features.ACL;

internal static class AclIntegrationUsers
{
    public static async Task<Role> RequireRole(PolyBucketDbContext db, string name)
    {
        var role = await db.Roles.FirstOrDefaultAsync(item => item.Name == name);
        role.ShouldNotBeNull();
        return role;
    }

    public static async Task SetPrimaryRole(PolyBucketDbContext db, Guid userId, Guid roleId)
    {
        var user = await db.Users.Include(item => item.UserRoles).FirstAsync(item => item.Id == userId);
        user.RoleId = roleId;
        db.UserRoles.RemoveRange(user.UserRoles);
        db.UserRoles.Add(new UserRole { UserId = userId, RoleId = roleId });
        await db.SaveChangesAsync();
    }

    public static async Task<Role> AddRole(
        PolyBucketDbContext db,
        string name,
        int priority,
        bool isSystem = false,
        bool canBeDeleted = true,
        bool isActive = true,
        string? description = null)
    {
        var role = new Role
        {
            Id = Guid.NewGuid(),
            Name = name,
            Description = description ?? name,
            Priority = priority,
            IsSystemRole = isSystem,
            CanBeDeleted = canBeDeleted,
            IsActive = isActive
        };
        db.Roles.Add(role);
        await db.SaveChangesAsync();
        return role;
    }

    public static async Task<Permission> EnsurePermission(PolyBucketDbContext db, string name)
    {
        var permission = await db.Permissions.FirstOrDefaultAsync(item => item.Name == name);
        if (permission != null)
        {
            return permission;
        }

        permission = new Permission
        {
            Id = Guid.NewGuid(),
            Name = name,
            Description = name,
            Category = "Test",
            IsActive = true
        };
        db.Permissions.Add(permission);
        await db.SaveChangesAsync();
        return permission;
    }

    public static async Task Grant(PolyBucketDbContext db, Guid roleId, string permissionName)
    {
        var permission = await EnsurePermission(db, permissionName);
        var existing = await db.RolePermissions.FirstOrDefaultAsync(row => row.RoleId == roleId && row.PermissionId == permission.Id);
        if (existing == null)
        {
            db.RolePermissions.Add(new RolePermission
            {
                Id = Guid.NewGuid(),
                RoleId = roleId,
                PermissionId = permission.Id,
                IsGranted = true
            });
        }
        else
        {
            existing.IsGranted = true;
        }

        await db.SaveChangesAsync();
    }

    public static async Task AddOverride(
        PolyBucketDbContext db,
        Guid userId,
        string permissionName,
        bool isGranted,
        DateTime? expiresAt,
        Guid grantedByUserId)
    {
        var permission = await EnsurePermission(db, permissionName);
        db.UserPermissions.Add(new UserPermission
        {
            Id = Guid.NewGuid(),
            UserId = userId,
            PermissionId = permission.Id,
            IsGranted = isGranted,
            ExpiresAt = expiresAt,
            Reason = permissionName,
            GrantedByUserId = grantedByUserId,
            CreatedAt = DateTime.UtcNow,
            CreatedById = grantedByUserId
        });
        await db.SaveChangesAsync();
    }
}

public abstract class AclIntegrationTest : global::PolyBucket.Api.Tests.BaseIntegrationTest
{
    protected const string Password = "TestPassword123!";

    protected AclIntegrationTest(global::PolyBucket.Api.Tests.TestCollectionFixture testFixture) : base(testFixture)
    {
    }

    protected async Task<HttpClient> ClientFor(string email, string roleName)
    {
        var user = await CreateTestUser(email, Password);
        var role = await AclIntegrationUsers.RequireRole(DbContext, roleName);
        await AclIntegrationUsers.SetPrimaryRole(DbContext, user.Id, role.Id);
        return await AuthorizedClient(email);
    }

    protected async Task<HttpClient> AuthorizedClient(string email)
    {
        var client = Factory.CreateClient();
        var token = await GetAuthTokenWithClient(client, email, Password);
        client.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue("Bearer", token);
        return client;
    }
}

internal sealed class RoleListResponse
{
    public List<RoleItem> Roles { get; set; } = new();
    public PageItem Pagination { get; set; } = new();
}

internal sealed class RoleItem
{
    public Guid Id { get; set; }
    public string Name { get; set; } = string.Empty;
    public string Description { get; set; } = string.Empty;
    public int Priority { get; set; }
    public bool IsActive { get; set; }
    public List<string> Permissions { get; set; } = new();
    public int UserCount { get; set; }
}

internal sealed class PageItem
{
    public int Page { get; set; }
    public int PageSize { get; set; }
    public int TotalCount { get; set; }
    public int TotalPages { get; set; }
    public bool HasNextPage { get; set; }
    public bool HasPreviousPage { get; set; }
}

internal sealed class CatalogItem
{
    public string Name { get; set; } = string.Empty;
    public string Category { get; set; } = string.Empty;
    public string Description { get; set; } = string.Empty;
}

internal sealed class PermissionsBody
{
    public Guid UserId { get; set; }
    public List<string> EffectivePermissions { get; set; } = new();
    public List<OverrideItem> PermissionOverrides { get; set; } = new();
}

internal sealed class OverrideItem
{
    public string PermissionName { get; set; } = string.Empty;
    public bool IsGranted { get; set; }
    public DateTime? ExpiresAt { get; set; }
}

internal sealed class ModerationBody
{
    public bool CanModerate { get; set; }
    public string ModeratorRole { get; set; } = string.Empty;
    public string TargetRole { get; set; } = string.Empty;
}
