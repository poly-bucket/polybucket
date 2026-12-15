using System.Net;
using System.Net.Http.Json;
using Microsoft.EntityFrameworkCore;
using PolyBucket.Api.Features.ACL.Domain;
using PolyBucket.Api.Tests;
using PolyBucket.Api.Tests.Features.ACL;
using Shouldly;
using Xunit;

namespace PolyBucket.Api.Tests.Features.ACL.GrantUserPermission;

[Collection("TestCollection")]
public class GrantUserPermissionIntegrationTests : AclIntegrationTest
{
    public GrantUserPermissionIntegrationTests(TestCollectionFixture testFixture) : base(testFixture)
    {
    }

    [Fact(DisplayName = "When the caller is anonymous, POST grant returns Unauthorized.")]
    public async Task Grant_Anonymous_ReturnsUnauthorized()
    {
        // Arrange
        await ResetStateAsync();
        using var client = Factory.CreateClient();

        // Act
        var response = await client.PostAsJsonAsync($"/api/admin/user-permissions/{Guid.NewGuid()}/permissions/grant", new { permission = "model.view.public" });

        // Assert
        response.StatusCode.ShouldBe(HttpStatusCode.Unauthorized);
    }

    [Fact(DisplayName = "When the caller lacks manage-permissions, POST grant returns Forbidden.")]
    public async Task Grant_User_ReturnsForbidden()
    {
        // Arrange
        await ResetStateAsync();
        var target = await CreateTestUser("grant-target-deny@test.com", Password);
        using var client = await ClientFor("grant-user@test.com", "User");

        // Act
        var response = await client.PostAsJsonAsync(Url(target.Id), new { permission = "model.view.public" });

        // Assert
        response.StatusCode.ShouldBe(HttpStatusCode.Forbidden);
    }

    [Fact(DisplayName = "When an admin grants a permission twice, the override stores reason and expiry and replaces the row.")]
    public async Task Grant_Admin_ReplacesOverride()
    {
        // Arrange
        await ResetStateAsync();
        var target = await CreateTestUser("grant-target@test.com", Password);
        var name = $"grant.view.{Guid.NewGuid():N}";
        await AclIntegrationUsers.EnsurePermission(DbContext, name);
        var expires = DateTime.UtcNow.AddDays(2);
        using var client = await ClientFor("grant-admin@test.com", "Admin");

        // Act
        var first = await client.PostAsJsonAsync(Url(target.Id), new { permission = name, reason = "one", expiresAt = expires });
        var second = await client.PostAsJsonAsync(Url(target.Id), new { permission = name, reason = "two", expiresAt = expires });

        // Assert
        first.StatusCode.ShouldBe(HttpStatusCode.OK);
        second.StatusCode.ShouldBe(HttpStatusCode.OK);
        DbContext.ChangeTracker.Clear();
        var rows = await DbContext.UserPermissions.AsNoTracking().Include(row => row.Permission).Where(row => row.UserId == target.Id).ToListAsync();
        rows.Count.ShouldBe(1);
        rows[0].Permission.Name.ShouldBe(name);
        rows[0].IsGranted.ShouldBeTrue();
        rows[0].Reason.ShouldBe("two");
        rows[0].ExpiresAt.ShouldNotBeNull();
    }

    [Fact(DisplayName = "When manage-permissions is on an extra role, POST grant returns Ok.")]
    public async Task Grant_ExtraRolePermission_ReturnsOk()
    {
        // Arrange
        await ResetStateAsync();
        var caller = await CreateTestUser("grant-extra@test.com", Password);
        var target = await CreateTestUser("grant-extra-target@test.com", Password);
        var bare = await AclIntegrationUsers.AddRole(DbContext, $"Bare{Guid.NewGuid():N}", 10);
        await AclIntegrationUsers.SetPrimaryRole(DbContext, caller.Id, bare.Id);
        var name = $"extra.view.{Guid.NewGuid():N}";
        await AclIntegrationUsers.EnsurePermission(DbContext, name);
        using var deniedClient = await AuthorizedClient("grant-extra@test.com");
        var denied = await deniedClient.PostAsJsonAsync(Url(target.Id), new { permission = name });
        denied.StatusCode.ShouldBe(HttpStatusCode.Forbidden);
        var editors = await AclIntegrationUsers.AddRole(DbContext, $"Perms{Guid.NewGuid():N}", 40);
        await AclIntegrationUsers.Grant(DbContext, editors.Id, PermissionConstants.ADMIN_MANAGE_PERMISSIONS);
        DbContext.UserRoles.Add(new UserRole { UserId = caller.Id, RoleId = editors.Id });
        await DbContext.SaveChangesAsync();

        // Act
        using var allowedClient = await AuthorizedClient("grant-extra@test.com");
        var allowed = await allowedClient.PostAsJsonAsync(Url(target.Id), new { permission = name, reason = "extra" });

        // Assert
        allowed.StatusCode.ShouldBe(HttpStatusCode.OK);
    }

    [Fact(DisplayName = "When a non-admin grants an admin permission, POST grant returns Forbidden.")]
    public async Task Grant_AdminPermissionByNonAdmin_ReturnsForbidden()
    {
        // Arrange
        await ResetStateAsync();
        var callerRole = await AclIntegrationUsers.AddRole(DbContext, $"Granter{Guid.NewGuid():N}", 40);
        await AclIntegrationUsers.Grant(DbContext, callerRole.Id, PermissionConstants.ADMIN_MANAGE_PERMISSIONS);
        var caller = await CreateTestUser("grant-nonadmin@test.com", Password);
        await AclIntegrationUsers.SetPrimaryRole(DbContext, caller.Id, callerRole.Id);
        var target = await CreateTestUser("grant-admin-perm-target@test.com", Password);
        using var client = await AuthorizedClient("grant-nonadmin@test.com");

        // Act
        var response = await client.PostAsJsonAsync(Url(target.Id), new { permission = PermissionConstants.ADMIN_MANAGE_ROLES });

        // Assert
        response.StatusCode.ShouldBe(HttpStatusCode.Forbidden);
    }

    [Fact(DisplayName = "When the permission name is unknown, POST grant returns BadRequest.")]
    public async Task Grant_UnknownPermission_ReturnsBadRequest()
    {
        // Arrange
        await ResetStateAsync();
        var target = await CreateTestUser("grant-unknown-target@test.com", Password);
        using var client = await ClientFor("grant-unknown@test.com", "Admin");

        // Act
        var response = await client.PostAsJsonAsync(Url(target.Id), new { permission = $"missing.{Guid.NewGuid():N}" });

        // Assert
        response.StatusCode.ShouldBe(HttpStatusCode.BadRequest);
    }

    [Fact(DisplayName = "When the permission or reason is invalid, POST grant returns BadRequest.")]
    public async Task Grant_InvalidBody_ReturnsBadRequest()
    {
        // Arrange
        await ResetStateAsync();
        var target = await CreateTestUser("grant-invalid-target@test.com", Password);
        using var client = await ClientFor("grant-invalid@test.com", "Admin");

        // Act
        var empty = await client.PostAsJsonAsync(Url(target.Id), new { permission = "" });
        var longReason = await client.PostAsJsonAsync(Url(target.Id), new { permission = "model.view.public", reason = new string('x', 501) });

        // Assert
        empty.StatusCode.ShouldBe(HttpStatusCode.BadRequest);
        longReason.StatusCode.ShouldBe(HttpStatusCode.BadRequest);
    }

    private static string Url(Guid userId) => $"/api/admin/user-permissions/{userId}/permissions/grant";
}
