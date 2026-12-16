using System;
using System.Collections.Generic;
using System.IdentityModel.Tokens.Jwt;
using System.Net;
using System.Net.Http.Json;
using System.Threading.Tasks;
using Microsoft.EntityFrameworkCore;
using PolyBucket.Api.Features.ACL.Domain;
using PolyBucket.Database.Entities.ACL;
using PolyBucket.Database.Entities.Models;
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

    [Fact(DisplayName = "When the update has no token, the API returns 401.")]
    public async Task Update_NoToken_ReturnsUnauthorized()
    {
        // Arrange
        await ResetStateAsync();
        var target = await CreateTestUser("update-auth-target@test.com", "TargetPassword123!");
        var userRole = await RequireRole("User");
        using var client = Factory.CreateClient();

        // Act
        var response = await client.PutAsJsonAsync($"/api/admin/users/{target.Id}", Body(target, userRole.Id, target.Email));

        // Assert
        response.StatusCode.ShouldBe(HttpStatusCode.Unauthorized);
    }

    [Fact(DisplayName = "When the caller cannot manage users, the update returns 403.")]
    public async Task Update_MissingPermission_ReturnsForbidden()
    {
        // Arrange
        await ResetStateAsync();
        await CreateTestUser("update-plain@test.com", "TargetPassword123!");
        var target = await CreateTestUser("update-plain-target@test.com", "TargetPassword123!");
        var userRole = await RequireRole("User");
        var token = await GetAuthToken("update-plain@test.com", "TargetPassword123!");
        SetAuthHeaders(token);

        // Act
        var response = await Client.PutAsJsonAsync($"/api/admin/users/{target.Id}", Body(target, userRole.Id, target.Email));

        // Assert
        response.StatusCode.ShouldBe(HttpStatusCode.Forbidden);
    }

    [Fact(DisplayName = "When the email is already registered, the update returns Conflict.")]
    public async Task Update_DuplicateEmail_ReturnsConflict()
    {
        // Arrange
        await ResetStateAsync();
        var admin = await CreateTestUser("update-email-admin@test.com", "AdminPassword123!");
        await SetPrimaryRole(admin.Id, (await RequireRole("Admin")).Id);
        var target = await CreateTestUser("update-email-target@test.com", "TargetPassword123!");
        var other = await CreateTestUser("update-email-other@test.com", "TargetPassword123!");
        var userRole = await RequireRole("User");
        var token = await GetAuthToken("update-email-admin@test.com", "AdminPassword123!");
        SetAuthHeaders(token);

        // Act
        var response = await Client.PutAsJsonAsync($"/api/admin/users/{target.Id}", Body(target, userRole.Id, other.Email));

        // Assert
        response.StatusCode.ShouldBe(HttpStatusCode.Conflict);
    }

    [Fact(DisplayName = "When the account is federated, the update returns Conflict.")]
    public async Task Update_Federated_ReturnsConflict()
    {
        // Arrange
        await ResetStateAsync();
        var admin = await CreateTestUser("update-fed-admin@test.com", "AdminPassword123!");
        await SetPrimaryRole(admin.Id, (await RequireRole("Admin")).Id);
        var target = await CreateTestUser("update-fed-target@test.com", "TargetPassword123!");
        target.IsFederated = true;
        await DbContext.SaveChangesAsync();
        var userRole = await RequireRole("User");
        var token = await GetAuthToken("update-fed-admin@test.com", "AdminPassword123!");
        SetAuthHeaders(token);

        // Act
        var response = await Client.PutAsJsonAsync($"/api/admin/users/{target.Id}", Body(target, userRole.Id, target.Email));

        // Assert
        response.StatusCode.ShouldBe(HttpStatusCode.Conflict);
    }

    [Fact(DisplayName = "When an admin removes the admin role from their own account, the update returns 403.")]
    public async Task Update_RemoveOwnAdminRole_ReturnsForbidden()
    {
        // Arrange
        await ResetStateAsync();
        var admin = await CreateTestUser("update-self-admin@test.com", "AdminPassword123!");
        await SetPrimaryRole(admin.Id, (await RequireRole("Admin")).Id);
        var userRole = await RequireRole("User");
        var token = await GetAuthToken("update-self-admin@test.com", "AdminPassword123!");
        SetAuthHeaders(token);

        // Act
        var response = await Client.PutAsJsonAsync($"/api/admin/users/{admin.Id}", Body(admin, userRole.Id, admin.Email));

        // Assert
        response.StatusCode.ShouldBe(HttpStatusCode.Forbidden);
        (await response.Content.ReadAsStringAsync()).ShouldContain("cannot remove the admin role");
    }

    [Fact(DisplayName = "When an admin changes the email, email verification is cleared.")]
    public async Task Update_EmailChange_ClearsVerification()
    {
        // Arrange
        await ResetStateAsync();
        var admin = await CreateTestUser("update-verify-admin@test.com", "AdminPassword123!");
        await SetPrimaryRole(admin.Id, (await RequireRole("Admin")).Id);
        var target = await CreateTestUser("update-verify-target@test.com", "TargetPassword123!");
        target.EmailVerifiedAt = DateTime.UtcNow;
        await DbContext.SaveChangesAsync();
        var userRole = await RequireRole("User");
        var token = await GetAuthToken("update-verify-admin@test.com", "AdminPassword123!");
        SetAuthHeaders(token);

        // Act
        var response = await Client.PutAsJsonAsync($"/api/admin/users/{target.Id}", Body(target, userRole.Id, "renamed-verify@test.com"));

        // Assert
        response.StatusCode.ShouldBe(HttpStatusCode.OK);
        DbContext.ChangeTracker.Clear();
        var stored = await DbContext.Users.AsNoTracking().SingleAsync(user => user.Id == target.Id);
        stored.Email.ShouldBe("renamed-verify@test.com");
        stored.EmailVerifiedAt.ShouldBeNull();
    }

    private static object Body(User target, Guid roleId, string email) => new
    {
        email,
        username = target.Username,
        isProfilePublic = true,
        showEmail = false,
        showLastLogin = false,
        showStatistics = true,
        primaryRoleId = roleId,
        roleIds = new[] { roleId }
    };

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
