using System.Net;
using System.Net.Http.Json;
using Microsoft.EntityFrameworkCore;
using PolyBucket.Api.Features.ACL.Domain;
using PolyBucket.Api.Tests;
using PolyBucket.Api.Tests.Features.ACL;
using Shouldly;
using Xunit;

namespace PolyBucket.Api.Tests.Features.ACL.AssignUserRole;

[Collection("TestCollection")]
public class AssignUserRoleIntegrationTests : AclIntegrationTest
{
    public AssignUserRoleIntegrationTests(TestCollectionFixture testFixture) : base(testFixture)
    {
    }

    [Fact(DisplayName = "When the caller is anonymous, POST /api/admin/user-permissions/{userId}/role returns Unauthorized.")]
    public async Task AssignUserRole_Anonymous_ReturnsUnauthorized()
    {
        // Arrange
        await ResetStateAsync();
        using var client = Factory.CreateClient();
        var userRole = await AclIntegrationUsers.RequireRole(DbContext, "User");

        // Act
        var response = await client.PostAsJsonAsync($"/api/admin/user-permissions/{Guid.NewGuid()}/role", new { roleId = userRole.Id });

        // Assert
        response.StatusCode.ShouldBe(HttpStatusCode.Unauthorized);
    }

    [Fact(DisplayName = "When the caller lacks manage-users, POST /api/admin/user-permissions/{userId}/role returns Forbidden.")]
    public async Task AssignUserRole_User_ReturnsForbidden()
    {
        // Arrange
        await ResetStateAsync();
        var target = await CreateTestUser("assign-target-deny@test.com", Password);
        var userRole = await AclIntegrationUsers.RequireRole(DbContext, "User");
        using var client = await ClientFor("assign-role-user@test.com", "User");

        // Act
        var response = await client.PostAsJsonAsync($"/api/admin/user-permissions/{target.Id}/role", new { roleId = userRole.Id });

        // Assert
        response.StatusCode.ShouldBe(HttpStatusCode.Forbidden);
    }

    [Fact(DisplayName = "When an admin assigns Moderator, the primary role replaces other memberships.")]
    public async Task AssignUserRole_Admin_ReplacesMembership()
    {
        // Arrange
        await ResetStateAsync();
        var target = await CreateTestUser("assign-target@test.com", Password);
        var moderator = await AclIntegrationUsers.RequireRole(DbContext, "Moderator");
        using var client = await ClientFor("assign-role-admin@test.com", "Admin");

        // Act
        var response = await client.PostAsJsonAsync($"/api/admin/user-permissions/{target.Id}/role", new { roleId = moderator.Id });

        // Assert
        response.StatusCode.ShouldBe(HttpStatusCode.OK);
        DbContext.ChangeTracker.Clear();
        var stored = await DbContext.Users.AsNoTracking().Include(user => user.UserRoles).FirstAsync(user => user.Id == target.Id);
        stored.RoleId.ShouldBe(moderator.Id);
        stored.UserRoles.Count.ShouldBe(1);
        stored.UserRoles.Single().RoleId.ShouldBe(moderator.Id);
    }

    [Fact(DisplayName = "When manage-users is on an extra role, POST /api/admin/user-permissions/{userId}/role returns Ok.")]
    public async Task AssignUserRole_ExtraRolePermission_ReturnsOk()
    {
        // Arrange
        await ResetStateAsync();
        var caller = await CreateTestUser("assign-extra@test.com", Password);
        var target = await CreateTestUser("assign-extra-target@test.com", Password);
        var bare = await AclIntegrationUsers.AddRole(DbContext, $"Bare{Guid.NewGuid():N}", 10);
        await AclIntegrationUsers.SetPrimaryRole(DbContext, caller.Id, bare.Id);
        var userRole = await AclIntegrationUsers.RequireRole(DbContext, "User");
        using var deniedClient = await AuthorizedClient("assign-extra@test.com");
        var denied = await deniedClient.PostAsJsonAsync($"/api/admin/user-permissions/{target.Id}/role", new { roleId = userRole.Id });
        denied.StatusCode.ShouldBe(HttpStatusCode.Forbidden);
        var editors = await AclIntegrationUsers.AddRole(DbContext, $"Editors{Guid.NewGuid():N}", 40);
        await AclIntegrationUsers.Grant(DbContext, editors.Id, PermissionConstants.ADMIN_MANAGE_USERS);
        await AclIntegrationUsers.Grant(DbContext, editors.Id, PermissionConstants.ADMIN_MANAGE_ROLES);
        DbContext.UserRoles.Add(new UserRole { UserId = caller.Id, RoleId = editors.Id });
        await DbContext.SaveChangesAsync();

        // Act
        using var allowedClient = await AuthorizedClient("assign-extra@test.com");
        var allowed = await allowedClient.PostAsJsonAsync($"/api/admin/user-permissions/{target.Id}/role", new { roleId = userRole.Id });

        // Assert
        allowed.StatusCode.ShouldBe(HttpStatusCode.OK);
    }

    [Fact(DisplayName = "When a non-admin assigns the Admin role, the call returns Forbidden.")]
    public async Task AssignUserRole_NonAdminAssignsAdmin_ReturnsForbidden()
    {
        // Arrange
        await ResetStateAsync();
        var target = await CreateTestUser("assign-admin-target@test.com", Password);
        var adminRole = await AclIntegrationUsers.RequireRole(DbContext, "Admin");
        using var client = await ClientFor("assign-not-admin@test.com", "User");

        // Act
        var response = await client.PostAsJsonAsync($"/api/admin/user-permissions/{target.Id}/role", new { roleId = adminRole.Id });

        // Assert
        response.StatusCode.ShouldBe(HttpStatusCode.Forbidden);
    }

    [Fact(DisplayName = "When the role id is unknown, POST /api/admin/user-permissions/{userId}/role returns Forbidden.")]
    public async Task AssignUserRole_UnknownRole_ReturnsForbidden()
    {
        // Arrange
        await ResetStateAsync();
        var target = await CreateTestUser("assign-miss-role@test.com", Password);
        using var client = await ClientFor("assign-miss-role-admin@test.com", "Admin");

        // Act
        var response = await client.PostAsJsonAsync($"/api/admin/user-permissions/{target.Id}/role", new { roleId = Guid.NewGuid() });

        // Assert
        response.StatusCode.ShouldBe(HttpStatusCode.Forbidden);
    }

    [Fact(DisplayName = "When the user id is unknown, POST /api/admin/user-permissions/{userId}/role returns BadRequest.")]
    public async Task AssignUserRole_UnknownUser_ReturnsBadRequest()
    {
        // Arrange
        await ResetStateAsync();
        var userRole = await AclIntegrationUsers.RequireRole(DbContext, "User");
        using var client = await ClientFor("assign-miss-user@test.com", "Admin");

        // Act
        var response = await client.PostAsJsonAsync($"/api/admin/user-permissions/{Guid.NewGuid()}/role", new { roleId = userRole.Id });

        // Assert
        response.StatusCode.ShouldBe(HttpStatusCode.BadRequest);
    }

    [Fact(DisplayName = "When roleId is null, POST /api/admin/user-permissions/{userId}/role returns BadRequest.")]
    public async Task AssignUserRole_NullRoleId_ReturnsBadRequest()
    {
        // Arrange
        await ResetStateAsync();
        var target = await CreateTestUser("assign-null-role@test.com", Password);
        using var client = await ClientFor("assign-null-admin@test.com", "Admin");

        // Act
        var response = await client.PostAsJsonAsync($"/api/admin/user-permissions/{target.Id}/role", new { roleId = (Guid?)null });

        // Assert
        response.StatusCode.ShouldBe(HttpStatusCode.BadRequest);
    }
}
