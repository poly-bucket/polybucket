using System;
using System.Collections.Generic;
using System.IdentityModel.Tokens.Jwt;
using System.Net;
using System.Net.Http.Json;
using System.Threading.Tasks;
using Microsoft.EntityFrameworkCore;
using PolyBucket.Api.Features.ACL.Domain;
using PolyBucket.Database.Entities.ACL;
using Shouldly;
using Xunit;

namespace PolyBucket.Api.Tests.Features.Users.UpdateUserAsAdmin;

[Collection("TestCollection")]
public class UpdateUserAsAdminIntegrationTests : BaseIntegrationTest
{
    public UpdateUserAsAdminIntegrationTests(TestCollectionFixture testFixture) : base(testFixture)
    {
    }

    [Fact(DisplayName = "When an admin updates an account, the saved profile and both roles are returned.")]
    public async Task Update_ProfileAndSecondRole_PersistsMembership()
    {
        // Arrange
        await ResetStateAsync();
        var admin = await CreateTestUser("admin-edit@test.com", "AdminPassword123!");
        var adminRole = await RequireRole("Admin");
        await SetPrimaryRole(admin.Id, adminRole.Id);
        var target = await CreateTestUser("target-edit@test.com", "TargetPassword123!");
        var userRole = await RequireRole("User");
        var moderatorRole = await RequireRole("Moderator");
        var token = await GetAuthToken("admin-edit@test.com", "AdminPassword123!");
        SetAuthHeaders(token);

        // Act
        var response = await Client.PutAsJsonAsync($"/api/admin/users/{target.Id}", new
        {
            email = "renamed-target@test.com",
            username = target.Username,
            bio = "Makes useful things",
            isProfilePublic = true,
            showEmail = true,
            showLastLogin = false,
            showStatistics = true,
            primaryRoleId = userRole.Id,
            roleIds = new[] { userRole.Id, moderatorRole.Id }
        });

        // Assert
        response.StatusCode.ShouldBe(HttpStatusCode.OK);
        var body = await response.Content.ReadFromJsonAsync<SavedUser>();
        body.ShouldNotBeNull();
        body.Email.ShouldBe("renamed-target@test.com");
        body.Bio.ShouldBe("Makes useful things");
        body.PrimaryRoleId.ShouldBe(userRole.Id);
        body.RoleIds.ShouldContain(userRole.Id);
        body.RoleIds.ShouldContain(moderatorRole.Id);

        var stored = await DbContext.Users.AsNoTracking().FirstAsync(user => user.Id == target.Id);
        stored.RoleId.ShouldBe(userRole.Id);
        var memberships = await DbContext.UserRoles.AsNoTracking()
            .Where(membership => membership.UserId == target.Id)
            .Select(membership => membership.RoleId)
            .ToListAsync();
        memberships.ShouldContain(userRole.Id);
        memberships.ShouldContain(moderatorRole.Id);
    }

    [Fact(DisplayName = "When Moderator is an extra role, the access token carries it and the role gate allows the call.")]
    public async Task ExtraModeratorRole_IsPresentOnTheAccessToken()
    {
        // Arrange
        await ResetStateAsync();
        var user = await CreateTestUser("extra-mod@test.com", "TargetPassword123!");
        var before = await GetAuthToken("extra-mod@test.com", "TargetPassword123!");
        RoleNames(before).ShouldNotContain("Moderator");
        using var beforeClient = Factory.CreateClient();
        beforeClient.DefaultRequestHeaders.Authorization = new System.Net.Http.Headers.AuthenticationHeaderValue("Bearer", before);
        var denied = await beforeClient.GetAsync("/api/comments/moderated");
        denied.StatusCode.ShouldBe(HttpStatusCode.Forbidden);
        (await denied.Content.ReadAsStringAsync()).ShouldNotContain("Comments are not available");

        var moderatorRole = await RequireRole("Moderator");
        DbContext.UserRoles.Add(new UserRole { UserId = user.Id, RoleId = moderatorRole.Id });
        await DbContext.SaveChangesAsync();

        // Act
        var after = await GetAuthToken("extra-mod@test.com", "TargetPassword123!");
        using var afterClient = Factory.CreateClient();
        afterClient.DefaultRequestHeaders.Authorization = new System.Net.Http.Headers.AuthenticationHeaderValue("Bearer", after);
        var allowed = await afterClient.GetAsync("/api/comments/moderated");
        var allowedBody = await allowed.Content.ReadAsStringAsync();

        // Assert
        RoleNames(after).ShouldContain("Moderator");
        (allowed.StatusCode == HttpStatusCode.OK || allowedBody.Contains("Comments are not available")).ShouldBeTrue();
    }

    [Fact(DisplayName = "When a permission exists only on an extra role, the permission gate allows the call.")]
    public async Task ExtraRolePermission_AllowsAdminUserRead()
    {
        // Arrange
        await ResetStateAsync();
        var caller = await CreateTestUser("bare-caller@test.com", "TargetPassword123!");
        var bareRole = new Role
        {
            Id = Guid.NewGuid(),
            Name = "Bare",
            Description = "No permissions",
            Priority = 10,
            IsActive = true
        };
        DbContext.Roles.Add(bareRole);
        await DbContext.SaveChangesAsync();
        await SetPrimaryRole(caller.Id, bareRole.Id);

        var deniedToken = await GetAuthToken("bare-caller@test.com", "TargetPassword123!");
        using var deniedClient = Factory.CreateClient();
        deniedClient.DefaultRequestHeaders.Authorization = new System.Net.Http.Headers.AuthenticationHeaderValue("Bearer", deniedToken);
        var denied = await deniedClient.GetAsync($"/api/admin/users/{caller.Id}");
        denied.StatusCode.ShouldBe(HttpStatusCode.Forbidden);

        var editors = new Role
        {
            Id = Guid.NewGuid(),
            Name = "Editors",
            Description = "Can manage users",
            Priority = 20,
            IsActive = true
        };
        var manageUsers = await DbContext.Permissions.FirstAsync(permission => permission.Name == PermissionConstants.ADMIN_MANAGE_USERS);
        DbContext.Roles.Add(editors);
        DbContext.RolePermissions.Add(new RolePermission
        {
            Id = Guid.NewGuid(),
            RoleId = editors.Id,
            PermissionId = manageUsers.Id,
            IsGranted = true
        });
        DbContext.UserRoles.Add(new UserRole { UserId = caller.Id, RoleId = editors.Id });
        await DbContext.SaveChangesAsync();

        // Act
        var allowedToken = await GetAuthToken("bare-caller@test.com", "TargetPassword123!");
        using var allowedClient = Factory.CreateClient();
        allowedClient.DefaultRequestHeaders.Authorization = new System.Net.Http.Headers.AuthenticationHeaderValue("Bearer", allowedToken);
        var allowed = await allowedClient.GetAsync($"/api/admin/users/{caller.Id}");

        // Assert
        allowed.StatusCode.ShouldBe(HttpStatusCode.OK);
    }

    [Fact(DisplayName = "When the username is already used, the update returns Conflict.")]
    public async Task Update_DuplicateUsername_ReturnsConflict()
    {
        // Arrange
        await ResetStateAsync();
        var admin = await CreateTestUser("admin-dup@test.com", "AdminPassword123!");
        await SetPrimaryRole(admin.Id, (await RequireRole("Admin")).Id);
        var target = await CreateTestUser("target-dup@test.com", "TargetPassword123!");
        var other = await CreateTestUser("other-dup@test.com", "TargetPassword123!");
        var userRole = await RequireRole("User");
        var token = await GetAuthToken("admin-dup@test.com", "AdminPassword123!");
        SetAuthHeaders(token);

        // Act
        var response = await Client.PutAsJsonAsync($"/api/admin/users/{target.Id}", new
        {
            email = target.Email,
            username = other.Username,
            isProfilePublic = true,
            showEmail = false,
            showLastLogin = false,
            showStatistics = true,
            primaryRoleId = userRole.Id,
            roleIds = new[] { userRole.Id }
        });

        // Assert
        response.StatusCode.ShouldBe(HttpStatusCode.Conflict);
    }

    private async Task<Role> RequireRole(string name)
    {
        var role = await DbContext.Roles.FirstOrDefaultAsync(item => item.Name == name);
        role.ShouldNotBeNull();
        return role;
    }

    private async Task SetPrimaryRole(Guid userId, Guid roleId)
    {
        var user = await DbContext.Users.Include(item => item.UserRoles).FirstAsync(item => item.Id == userId);
        user.RoleId = roleId;
        DbContext.UserRoles.RemoveRange(user.UserRoles);
        DbContext.UserRoles.Add(new UserRole { UserId = userId, RoleId = roleId });
        await DbContext.SaveChangesAsync();
    }

    private static List<string> RoleNames(string token)
    {
        var jwt = new JwtSecurityTokenHandler().ReadJwtToken(token);
        var names = new List<string>();
        foreach (var claim in jwt.Claims)
        {
            if (claim.Type == "role")
            {
                names.Add(claim.Value);
            }
        }
        return names;
    }

    private sealed class SavedUser
    {
        public string Email { get; set; } = string.Empty;
        public string? Bio { get; set; }
        public Guid? PrimaryRoleId { get; set; }
        public List<Guid> RoleIds { get; set; } = new();
    }
}
