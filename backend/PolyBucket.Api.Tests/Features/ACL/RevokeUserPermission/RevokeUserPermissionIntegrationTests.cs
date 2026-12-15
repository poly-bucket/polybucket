using System.Net;
using Microsoft.EntityFrameworkCore;
using PolyBucket.Api.Features.ACL.Domain;
using PolyBucket.Api.Tests;
using PolyBucket.Api.Tests.Features.ACL;
using Shouldly;
using Xunit;

namespace PolyBucket.Api.Tests.Features.ACL.RevokeUserPermission;

[Collection("TestCollection")]
public class RevokeUserPermissionIntegrationTests : AclIntegrationTest
{
    public RevokeUserPermissionIntegrationTests(TestCollectionFixture testFixture) : base(testFixture)
    {
    }

    [Fact(DisplayName = "When the caller is anonymous, DELETE a permission override returns Unauthorized.")]
    public async Task Revoke_Anonymous_ReturnsUnauthorized()
    {
        // Arrange
        await ResetStateAsync();
        using var client = Factory.CreateClient();

        // Act
        var response = await client.DeleteAsync(Url(Guid.NewGuid(), "model.view.public"));

        // Assert
        response.StatusCode.ShouldBe(HttpStatusCode.Unauthorized);
    }

    [Fact(DisplayName = "When the caller lacks manage-permissions, DELETE a permission override returns Forbidden.")]
    public async Task Revoke_User_ReturnsForbidden()
    {
        // Arrange
        await ResetStateAsync();
        var target = await CreateTestUser("revoke-target-deny@test.com", Password);
        using var client = await ClientFor("revoke-user@test.com", "User");

        // Act
        var response = await client.DeleteAsync(Url(target.Id, "model.view.public"));

        // Assert
        response.StatusCode.ShouldBe(HttpStatusCode.Forbidden);
    }

    [Fact(DisplayName = "When an override exists, DELETE removes the row.")]
    public async Task Revoke_ExistingOverride_RemovesRow()
    {
        // Arrange
        await ResetStateAsync();
        var admin = await CreateTestUser("revoke-admin@test.com", Password);
        await AclIntegrationUsers.SetPrimaryRole(DbContext, admin.Id, (await AclIntegrationUsers.RequireRole(DbContext, "Admin")).Id);
        var target = await CreateTestUser("revoke-target@test.com", Password);
        var name = $"revoke.view.{Guid.NewGuid():N}";
        await AclIntegrationUsers.AddOverride(DbContext, target.Id, name, true, null, admin.Id);
        using var client = await AuthorizedClient("revoke-admin@test.com");

        // Act
        var response = await client.DeleteAsync(Url(target.Id, name));

        // Assert
        response.StatusCode.ShouldBe(HttpStatusCode.OK);
        DbContext.ChangeTracker.Clear();
        (await DbContext.UserPermissions.AsNoTracking().AnyAsync(row => row.UserId == target.Id)).ShouldBeFalse();
    }

    [Fact(DisplayName = "When no override exists, DELETE returns Ok.")]
    public async Task Revoke_NoOverride_ReturnsOk()
    {
        // Arrange
        await ResetStateAsync();
        var target = await CreateTestUser("revoke-none-target@test.com", Password);
        var permission = await AclIntegrationUsers.EnsurePermission(DbContext, $"revoke.none.{Guid.NewGuid():N}");
        using var client = await ClientFor("revoke-none@test.com", "Admin");

        // Act
        var response = await client.DeleteAsync(Url(target.Id, permission.Name));

        // Assert
        response.StatusCode.ShouldBe(HttpStatusCode.OK);
    }

    [Fact(DisplayName = "When the permission name is unknown, DELETE returns BadRequest.")]
    public async Task Revoke_UnknownPermission_ReturnsBadRequest()
    {
        // Arrange
        await ResetStateAsync();
        var target = await CreateTestUser("revoke-unknown-target@test.com", Password);
        using var client = await ClientFor("revoke-unknown@test.com", "Admin");

        // Act
        var response = await client.DeleteAsync(Url(target.Id, $"missing.{Guid.NewGuid():N}"));

        // Assert
        response.StatusCode.ShouldBe(HttpStatusCode.BadRequest);
    }

    [Fact(DisplayName = "When a non-admin revokes an admin permission, DELETE returns Forbidden.")]
    public async Task Revoke_AdminPermissionByNonAdmin_ReturnsForbidden()
    {
        // Arrange
        await ResetStateAsync();
        var callerRole = await AclIntegrationUsers.AddRole(DbContext, $"Revoker{Guid.NewGuid():N}", 40);
        await AclIntegrationUsers.Grant(DbContext, callerRole.Id, PermissionConstants.ADMIN_MANAGE_PERMISSIONS);
        var caller = await CreateTestUser("revoke-nonadmin@test.com", Password);
        await AclIntegrationUsers.SetPrimaryRole(DbContext, caller.Id, callerRole.Id);
        var target = await CreateTestUser("revoke-admin-perm-target@test.com", Password);
        using var client = await AuthorizedClient("revoke-nonadmin@test.com");

        // Act
        var response = await client.DeleteAsync(Url(target.Id, PermissionConstants.ADMIN_MANAGE_ROLES));

        // Assert
        response.StatusCode.ShouldBe(HttpStatusCode.Forbidden);
    }

    private static string Url(Guid userId, string permission) =>
        $"/api/admin/user-permissions/{userId}/permissions/{Uri.EscapeDataString(permission)}";
}
