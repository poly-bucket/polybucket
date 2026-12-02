using System;
using System.Threading.Tasks;
using Microsoft.EntityFrameworkCore;
using PolyBucket.Api.Features.ACL.Services;
using PolyBucket.Database.Entities.ACL;
using PolyBucket.Database.Entities.Models;
using PolyBucket.Database.Persistence;
using Xunit;

namespace PolyBucket.Api.Tests.Features.ACL.Services;

public class PermissionServiceMembershipTests
{
    [Fact(DisplayName = "When a permission exists only on a second role, HasPermission grants it.")]
    public async Task HasPermission_SecondRole_GrantsPermission()
    {
        // Arrange
        await using var context = CreateContext();
        var userRole = Role("User", 100);
        var customRole = Role("Custom", 200);
        var permission = new Permission
        {
            Id = Guid.NewGuid(),
            Name = "custom.only",
            Description = "Custom only",
            Category = "Test",
            IsActive = true
        };
        var user = Account(userRole);
        context.AddRange(userRole, customRole, permission, user);
        context.UserRoles.Add(Membership(user, userRole));
        context.UserRoles.Add(Membership(user, customRole));
        context.RolePermissions.Add(new RolePermission
        {
            Id = Guid.NewGuid(),
            RoleId = customRole.Id,
            PermissionId = permission.Id,
            IsGranted = true
        });
        await context.SaveChangesAsync();
        var service = new PermissionService(context);

        // Act
        var granted = await service.HasPermissionAsync(user.Id, "custom.only");

        // Assert
        Assert.True(granted);
    }

    [Fact(DisplayName = "When only an extra role is Admin, IsAdminAsync returns true.")]
    public async Task IsAdmin_ExtraAdminRole_ReturnsTrue()
    {
        // Arrange
        await using var context = CreateContext();
        var userRole = Role("User", 100);
        var adminRole = Role("Admin", 1000);
        var user = Account(userRole);
        context.AddRange(userRole, adminRole, user);
        context.UserRoles.Add(Membership(user, userRole));
        context.UserRoles.Add(Membership(user, adminRole));
        await context.SaveChangesAsync();
        var service = new PermissionService(context);

        // Act
        var isAdmin = await service.IsAdminAsync(user.Id);

        // Assert
        Assert.True(isAdmin);
    }

    private static PolyBucketDbContext CreateContext()
    {
        var options = new DbContextOptionsBuilder<PolyBucketDbContext>()
            .UseInMemoryDatabase(Guid.NewGuid().ToString())
            .Options;
        return new PolyBucketDbContext(options);
    }

    private static Role Role(string name, int priority) => new()
    {
        Id = Guid.NewGuid(),
        Name = name,
        Description = name,
        Priority = priority,
        IsActive = true
    };

    private static User Account(Role primary) => new()
    {
        Id = Guid.NewGuid(),
        Email = $"{Guid.NewGuid():N}@example.com",
        Username = Guid.NewGuid().ToString("N")[..12],
        Salt = "salt",
        PasswordHash = "hash",
        RoleId = primary.Id,
        CreatedAt = DateTime.UtcNow
    };

    private static UserRole Membership(User user, Role role) => new()
    {
        UserId = user.Id,
        RoleId = role.Id
    };
}
