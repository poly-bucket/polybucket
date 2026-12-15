using System;
using System.Linq;
using System.Threading.Tasks;
using Microsoft.EntityFrameworkCore;
using PolyBucket.Api.Features.ACL.Domain;
using PolyBucket.Api.Features.ACL.Services;
using PolyBucket.Database.Entities.ACL;
using PolyBucket.Database.Entities.Models;
using PolyBucket.Database.Persistence;
using Shouldly;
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

    [Fact(DisplayName = "When the user does not exist, HasPermission returns false.")]
    public async Task HasPermission_MissingUser_ReturnsFalse()
    {
        // Arrange
        await using var context = CreateContext();
        var service = new PermissionService(context);

        // Act
        var granted = await service.HasPermissionAsync(Guid.NewGuid(), "model.view.public");

        // Assert
        granted.ShouldBeFalse();
    }

    [Fact(DisplayName = "When the user is an admin, GetUserPermissions returns every active permission name.")]
    public async Task GetUserPermissions_Admin_ReturnsActivePermissionNames()
    {
        // Arrange
        await using var context = CreateContext();
        var adminRole = Role("Admin", 1000);
        var admin = Account(adminRole);
        var active = NamedPermission("active.one");
        var second = NamedPermission("active.two");
        var inactive = NamedPermission("inactive.one");
        inactive.IsActive = false;
        context.AddRange(adminRole, admin, active, second, inactive);
        context.UserRoles.Add(Membership(admin, adminRole));
        await context.SaveChangesAsync();
        var service = new PermissionService(context);

        // Act
        var names = await service.GetUserPermissionsAsync(admin.Id);

        // Assert
        names.ShouldContain("active.one");
        names.ShouldContain("active.two");
        names.ShouldNotContain("inactive.one");
    }

    [Fact(DisplayName = "When a deny override exists, HasPermission ignores the role grant.")]
    public async Task HasPermission_DenyOverride_RemovesRoleGrant()
    {
        // Arrange
        await using var context = CreateContext();
        var userRole = Role("User", 100);
        var user = Account(userRole);
        var permission = NamedPermission("model.view.public");
        context.AddRange(userRole, user, permission);
        context.UserRoles.Add(Membership(user, userRole));
        context.RolePermissions.Add(Link(userRole, permission));
        context.UserPermissions.Add(new UserPermission
        {
            Id = Guid.NewGuid(),
            UserId = user.Id,
            PermissionId = permission.Id,
            IsGranted = false,
            CreatedAt = DateTime.UtcNow
        });
        await context.SaveChangesAsync();
        var service = new PermissionService(context);

        // Act
        var granted = await service.HasPermissionAsync(user.Id, permission.Name);
        var names = await service.GetUserPermissionsAsync(user.Id);

        // Assert
        granted.ShouldBeFalse();
        names.ShouldNotContain(permission.Name);
    }

    [Fact(DisplayName = "When a deny override is expired, HasPermission keeps the role grant.")]
    public async Task HasPermission_ExpiredOverride_IsIgnored()
    {
        // Arrange
        await using var context = CreateContext();
        var userRole = Role("User", 100);
        var user = Account(userRole);
        var permission = NamedPermission("model.view.public");
        context.AddRange(userRole, user, permission);
        context.UserRoles.Add(Membership(user, userRole));
        context.RolePermissions.Add(Link(userRole, permission));
        context.UserPermissions.Add(new UserPermission
        {
            Id = Guid.NewGuid(),
            UserId = user.Id,
            PermissionId = permission.Id,
            IsGranted = false,
            ExpiresAt = DateTime.UtcNow.AddMinutes(-5),
            CreatedAt = DateTime.UtcNow
        });
        await context.SaveChangesAsync();
        var service = new PermissionService(context);

        // Act
        var granted = await service.HasPermissionAsync(user.Id, permission.Name);

        // Assert
        granted.ShouldBeTrue();
    }

    [Fact(DisplayName = "When the user or the role is missing, CanManageRole returns false.")]
    public async Task CanManageRole_MissingUserOrRole_ReturnsFalse()
    {
        // Arrange
        await using var context = CreateContext();
        var userRole = Role("User", 100);
        var user = Account(userRole);
        context.AddRange(userRole, user);
        context.UserRoles.Add(Membership(user, userRole));
        await context.SaveChangesAsync();
        var service = new PermissionService(context);

        // Act
        var missingUser = await service.CanManageRoleAsync(Guid.NewGuid(), userRole.Id);
        var missingRole = await service.CanManageRoleAsync(user.Id, Guid.NewGuid());

        // Assert
        missingUser.ShouldBeFalse();
        missingRole.ShouldBeFalse();
    }

    [Fact(DisplayName = "When the actor is an admin, CanManageRole returns true.")]
    public async Task CanManageRole_Admin_ReturnsTrue()
    {
        // Arrange
        await using var context = CreateContext();
        var adminRole = Role("Admin", 1000);
        var target = Role("User", 100);
        var admin = Account(adminRole);
        context.AddRange(adminRole, target, admin);
        context.UserRoles.Add(Membership(admin, adminRole));
        await context.SaveChangesAsync();
        var service = new PermissionService(context);

        // Act
        var allowed = await service.CanManageRoleAsync(admin.Id, target.Id);

        // Assert
        allowed.ShouldBeTrue();
    }

    [Fact(DisplayName = "When a non-admin outranks the role and holds manage-roles, CanManageRole returns true.")]
    public async Task CanManageRole_HigherPriorityWithPermission_ReturnsTrue()
    {
        // Arrange
        await using var context = CreateContext();
        var actorRole = Role("Lead", 400);
        var target = Role("User", 100);
        var actor = Account(actorRole);
        var manage = NamedPermission(PermissionConstants.ADMIN_MANAGE_ROLES);
        context.AddRange(actorRole, target, actor, manage);
        context.UserRoles.Add(Membership(actor, actorRole));
        context.RolePermissions.Add(Link(actorRole, manage));
        await context.SaveChangesAsync();
        var service = new PermissionService(context);

        // Act
        var allowed = await service.CanManageRoleAsync(actor.Id, target.Id);

        // Assert
        allowed.ShouldBeTrue();
    }

    [Fact(DisplayName = "When a non-admin outranks the role without manage-roles, CanManageRole returns false.")]
    public async Task CanManageRole_HigherPriorityWithoutPermission_ReturnsFalse()
    {
        // Arrange
        await using var context = CreateContext();
        var actorRole = Role("Lead", 400);
        var target = Role("User", 100);
        var actor = Account(actorRole);
        context.AddRange(actorRole, target, actor);
        context.UserRoles.Add(Membership(actor, actorRole));
        await context.SaveChangesAsync();
        var service = new PermissionService(context);

        // Act
        var allowed = await service.CanManageRoleAsync(actor.Id, target.Id);

        // Assert
        allowed.ShouldBeFalse();
    }

    [Fact(DisplayName = "When the actor priority is not above the target, CanManageRole returns false.")]
    public async Task CanManageRole_PriorityNotHigher_ReturnsFalse()
    {
        // Arrange
        await using var context = CreateContext();
        var actorRole = Role("Peer", 100);
        var target = Role("User", 100);
        var actor = Account(actorRole);
        var manage = NamedPermission(PermissionConstants.ADMIN_MANAGE_ROLES);
        context.AddRange(actorRole, target, actor, manage);
        context.UserRoles.Add(Membership(actor, actorRole));
        context.RolePermissions.Add(Link(actorRole, manage));
        await context.SaveChangesAsync();
        var service = new PermissionService(context);

        // Act
        var allowed = await service.CanManageRoleAsync(actor.Id, target.Id);

        // Assert
        allowed.ShouldBeFalse();
    }

    [Fact(DisplayName = "When the actor is not an admin, CanDeleteRole returns false.")]
    public async Task CanDeleteRole_NonAdmin_ReturnsFalse()
    {
        // Arrange
        await using var context = CreateContext();
        var userRole = Role("User", 100);
        var target = Role("Custom", 50);
        var user = Account(userRole);
        context.AddRange(userRole, target, user);
        context.UserRoles.Add(Membership(user, userRole));
        await context.SaveChangesAsync();
        var service = new PermissionService(context);

        // Act
        var allowed = await service.CanDeleteRoleAsync(user.Id, target.Id);

        // Assert
        allowed.ShouldBeFalse();
    }

    [Fact(DisplayName = "When the Admin role cannot be deleted, CanDeleteRole returns false for an admin.")]
    public async Task CanDeleteRole_AdminRole_ReturnsFalse()
    {
        // Arrange
        await using var context = CreateContext();
        var adminRole = Role("Admin", 1000);
        adminRole.CanBeDeleted = false;
        var admin = Account(adminRole);
        context.AddRange(adminRole, admin);
        context.UserRoles.Add(Membership(admin, adminRole));
        await context.SaveChangesAsync();
        var service = new PermissionService(context);

        // Act
        var allowed = await service.CanDeleteRoleAsync(admin.Id, adminRole.Id);

        // Assert
        allowed.ShouldBeFalse();
    }

    [Fact(DisplayName = "When the target is another role, an admin CanDeleteRole returns true.")]
    public async Task CanDeleteRole_OtherRole_ReturnsTrue()
    {
        // Arrange
        await using var context = CreateContext();
        var adminRole = Role("Admin", 1000);
        var target = Role("Custom", 50);
        var admin = Account(adminRole);
        context.AddRange(adminRole, target, admin);
        context.UserRoles.Add(Membership(admin, adminRole));
        await context.SaveChangesAsync();
        var service = new PermissionService(context);

        // Act
        var allowed = await service.CanDeleteRoleAsync(admin.Id, target.Id);

        // Assert
        allowed.ShouldBeTrue();
    }

    [Fact(DisplayName = "When a user is missing, CanUserModerateUser returns false.")]
    public async Task CanUserModerateUser_MissingUser_ReturnsFalse()
    {
        // Arrange
        await using var context = CreateContext();
        var userRole = Role("User", 100);
        var user = Account(userRole);
        context.AddRange(userRole, user);
        await context.SaveChangesAsync();
        var service = new PermissionService(context);

        // Act
        var allowed = await service.CanUserModerateUserAsync(Guid.NewGuid(), user.Id);

        // Assert
        allowed.ShouldBeFalse();
    }

    [Fact(DisplayName = "When the target is an admin, only an admin can moderate them.")]
    public async Task CanUserModerateUser_AdminTarget_RequiresAdmin()
    {
        // Arrange
        await using var context = CreateContext();
        var userRole = Role("User", 100);
        var adminRole = Role("Admin", 1000);
        var user = Account(userRole);
        var admin = Account(adminRole);
        var otherAdmin = Account(adminRole);
        context.AddRange(userRole, adminRole, user, admin, otherAdmin);
        context.UserRoles.Add(Membership(user, userRole));
        context.UserRoles.Add(Membership(admin, adminRole));
        context.UserRoles.Add(Membership(otherAdmin, adminRole));
        await context.SaveChangesAsync();
        var service = new PermissionService(context);

        // Act
        var userDenied = await service.CanUserModerateUserAsync(user.Id, admin.Id);
        var adminAllowed = await service.CanUserModerateUserAsync(admin.Id, otherAdmin.Id);

        // Assert
        userDenied.ShouldBeFalse();
        adminAllowed.ShouldBeTrue();
    }

    [Fact(DisplayName = "When the moderator holds moderate-users, CanUserModerateUser returns true for a non-admin.")]
    public async Task CanUserModerateUser_WithPermission_ReturnsTrue()
    {
        // Arrange
        await using var context = CreateContext();
        var modRole = Role("Moderator", 500);
        var userRole = Role("User", 100);
        var moderator = Account(modRole);
        var target = Account(userRole);
        var permission = NamedPermission(PermissionConstants.MODERATION_MODERATE_USERS);
        context.AddRange(modRole, userRole, moderator, target, permission);
        context.UserRoles.Add(Membership(moderator, modRole));
        context.UserRoles.Add(Membership(target, userRole));
        context.RolePermissions.Add(Link(modRole, permission));
        await context.SaveChangesAsync();
        var service = new PermissionService(context);

        // Act
        var allowed = await service.CanUserModerateUserAsync(moderator.Id, target.Id);
        var denied = await service.CanUserModerateUserAsync(target.Id, moderator.Id);

        // Assert
        allowed.ShouldBeTrue();
        denied.ShouldBeFalse();
    }

    [Fact(DisplayName = "When the user, role, or actor is missing, AssignRole returns false.")]
    public async Task AssignRole_MissingParty_ReturnsFalse()
    {
        // Arrange
        await using var context = CreateContext();
        var userRole = Role("User", 100);
        var user = Account(userRole);
        var actor = Account(userRole);
        context.AddRange(userRole, user, actor);
        context.UserRoles.Add(Membership(user, userRole));
        context.UserRoles.Add(Membership(actor, userRole));
        await context.SaveChangesAsync();
        var service = new PermissionService(context);

        // Act
        var missingUser = await service.AssignRoleAsync(Guid.NewGuid(), userRole.Id, actor.Id);
        var missingRole = await service.AssignRoleAsync(user.Id, Guid.NewGuid(), actor.Id);
        var missingActor = await service.AssignRoleAsync(user.Id, userRole.Id, Guid.NewGuid());

        // Assert
        missingUser.ShouldBeFalse();
        missingRole.ShouldBeFalse();
        missingActor.ShouldBeFalse();
    }

    [Fact(DisplayName = "When a role is assigned, the primary role changes and the permission cache is dropped.")]
    public async Task AssignRole_Success_ReplacesMembershipAndDropsCache()
    {
        // Arrange
        await using var context = CreateContext();
        var userRole = Role("User", 100);
        var editorRole = Role("Editor", 400);
        var adminRole = Role("Admin", 1000);
        var view = NamedPermission("alpha.view");
        var edit = NamedPermission("beta.view");
        var target = Account(userRole);
        var admin = Account(adminRole);
        context.AddRange(userRole, editorRole, adminRole, view, edit, target, admin);
        context.UserRoles.Add(Membership(target, userRole));
        context.UserRoles.Add(Membership(admin, adminRole));
        context.RolePermissions.Add(Link(userRole, view));
        context.RolePermissions.Add(Link(editorRole, edit));
        await context.SaveChangesAsync();
        var service = new PermissionService(context);
        var before = await service.GetUserPermissionsAsync(target.Id);

        // Act
        var assigned = await service.AssignRoleAsync(target.Id, editorRole.Id, admin.Id);
        var after = await service.GetUserPermissionsAsync(target.Id);

        // Assert
        before.ShouldContain("alpha.view");
        before.ShouldNotContain("beta.view");
        assigned.ShouldBeTrue();
        after.ShouldContain("beta.view");
        after.ShouldNotContain("alpha.view");
        var stored = await context.Users.Include(user => user.UserRoles).FirstAsync(user => user.Id == target.Id);
        stored.RoleId.ShouldBe(editorRole.Id);
        stored.UserRoles.Count.ShouldBe(1);
        stored.UserRoles.Single().RoleId.ShouldBe(editorRole.Id);
    }

    [Fact(DisplayName = "When the permission name is unknown, GrantUserPermission returns false.")]
    public async Task GrantUserPermission_MissingPermission_ReturnsFalse()
    {
        // Arrange
        await using var context = CreateContext();
        var userRole = Role("User", 100);
        var adminRole = Role("Admin", 1000);
        var target = Account(userRole);
        var admin = Account(adminRole);
        context.AddRange(userRole, adminRole, target, admin);
        context.UserRoles.Add(Membership(admin, adminRole));
        await context.SaveChangesAsync();
        var service = new PermissionService(context);

        // Act
        var granted = await service.GrantUserPermissionAsync(target.Id, "missing.permission", admin.Id);

        // Assert
        granted.ShouldBeFalse();
    }

    [Fact(DisplayName = "When a permission is granted twice, the second override replaces the first.")]
    public async Task GrantUserPermission_SecondGrant_ReplacesOverride()
    {
        // Arrange
        await using var context = CreateContext();
        var userRole = Role("User", 100);
        var adminRole = Role("Admin", 1000);
        var target = Account(userRole);
        var admin = Account(adminRole);
        var permission = NamedPermission("model.view.public");
        context.AddRange(userRole, adminRole, target, admin, permission);
        context.UserRoles.Add(Membership(admin, adminRole));
        await context.SaveChangesAsync();
        var service = new PermissionService(context);
        var expires = DateTime.UtcNow.AddHours(2);

        // Act
        var first = await service.GrantUserPermissionAsync(target.Id, permission.Name, admin.Id, "one", null);
        var second = await service.GrantUserPermissionAsync(target.Id, permission.Name, admin.Id, "two", expires);

        // Assert
        first.ShouldBeTrue();
        second.ShouldBeTrue();
        var rows = await context.UserPermissions.Where(row => row.UserId == target.Id).ToListAsync();
        rows.Count.ShouldBe(1);
        rows[0].Reason.ShouldBe("two");
        rows[0].ExpiresAt.ShouldBe(expires);
        rows[0].IsGranted.ShouldBeTrue();
    }

    [Fact(DisplayName = "When the permission name is unknown, RevokeUserPermission returns false.")]
    public async Task RevokeUserPermission_UnknownPermission_ReturnsFalse()
    {
        // Arrange
        await using var context = CreateContext();
        var service = new PermissionService(context);

        // Act
        var revoked = await service.RevokeUserPermissionAsync(Guid.NewGuid(), "missing.permission");

        // Assert
        revoked.ShouldBeFalse();
    }

    [Fact(DisplayName = "When the user has no override, RevokeUserPermission returns true.")]
    public async Task RevokeUserPermission_NoOverride_ReturnsTrue()
    {
        // Arrange
        await using var context = CreateContext();
        var permission = NamedPermission("model.view.public");
        context.Add(permission);
        await context.SaveChangesAsync();
        var service = new PermissionService(context);

        // Act
        var revoked = await service.RevokeUserPermissionAsync(Guid.NewGuid(), permission.Name);

        // Assert
        revoked.ShouldBeTrue();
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

    private static Permission NamedPermission(string name) => new()
    {
        Id = Guid.NewGuid(),
        Name = name,
        Description = name,
        Category = "Test",
        IsActive = true
    };

    private static RolePermission Link(Role role, Permission permission) => new()
    {
        Id = Guid.NewGuid(),
        RoleId = role.Id,
        PermissionId = permission.Id,
        IsGranted = true
    };
}
