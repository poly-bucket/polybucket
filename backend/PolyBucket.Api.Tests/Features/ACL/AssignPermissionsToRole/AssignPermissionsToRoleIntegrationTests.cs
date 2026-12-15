using System.Net;
using System.Net.Http.Json;
using Microsoft.EntityFrameworkCore;
using PolyBucket.Api.Tests;
using PolyBucket.Api.Tests.Features.ACL;
using Shouldly;
using Xunit;

namespace PolyBucket.Api.Tests.Features.ACL.AssignPermissionsToRole;

[Collection("TestCollection")]
public class AssignPermissionsToRoleIntegrationTests : AclIntegrationTest
{
    public AssignPermissionsToRoleIntegrationTests(TestCollectionFixture testFixture) : base(testFixture)
    {
    }

    [Fact(DisplayName = "When the caller is anonymous, POST /api/admin/roles/{id}/permissions returns Unauthorized.")]
    public async Task AssignPermissions_Anonymous_ReturnsUnauthorized()
    {
        // Arrange
        await ResetStateAsync();
        using var client = Factory.CreateClient();

        // Act
        var response = await client.PostAsJsonAsync($"/api/admin/roles/{Guid.NewGuid()}/permissions", new { permissionNames = new[] { "model.view.public" } });

        // Assert
        response.StatusCode.ShouldBe(HttpStatusCode.Unauthorized);
    }

    [Fact(DisplayName = "When the caller lacks manage-roles, POST /api/admin/roles/{id}/permissions returns Forbidden.")]
    public async Task AssignPermissions_User_ReturnsForbidden()
    {
        // Arrange
        await ResetStateAsync();
        var role = await AclIntegrationUsers.AddRole(DbContext, $"Assign{Guid.NewGuid():N}", 30);
        using var client = await ClientFor("assign-user@test.com", "User");

        // Act
        var response = await client.PostAsJsonAsync($"/api/admin/roles/{role.Id}/permissions", new { permissionNames = new[] { "model.view.public" } });

        // Assert
        response.StatusCode.ShouldBe(HttpStatusCode.Forbidden);
    }

    [Fact(DisplayName = "When a known permission is assigned, the role permission is granted once.")]
    public async Task AssignPermissions_KnownPermission_GrantsOnce()
    {
        // Arrange
        await ResetStateAsync();
        var role = await AclIntegrationUsers.AddRole(DbContext, $"Grant{Guid.NewGuid():N}", 30);
        var permission = await AclIntegrationUsers.EnsurePermission(DbContext, $"assign.once.{Guid.NewGuid():N}");
        using var client = await ClientFor("assign-admin@test.com", "Admin");

        // Act
        var first = await client.PostAsJsonAsync($"/api/admin/roles/{role.Id}/permissions", new { permissionNames = new[] { permission.Name } });
        var second = await client.PostAsJsonAsync($"/api/admin/roles/{role.Id}/permissions", new { permissionNames = new[] { permission.Name } });

        // Assert
        first.StatusCode.ShouldBe(HttpStatusCode.OK);
        second.StatusCode.ShouldBe(HttpStatusCode.OK);
        DbContext.ChangeTracker.Clear();
        var rows = await DbContext.RolePermissions.AsNoTracking()
            .Where(row => row.RoleId == role.Id && row.PermissionId == permission.Id)
            .ToListAsync();
        rows.Count.ShouldBe(1);
        rows[0].IsGranted.ShouldBeTrue();
    }

    [Fact(DisplayName = "When the permission list is empty, POST /api/admin/roles/{id}/permissions adds no row.")]
    public async Task AssignPermissions_EmptyList_AddsNoRow()
    {
        // Arrange
        await ResetStateAsync();
        var role = await AclIntegrationUsers.AddRole(DbContext, $"Empty{Guid.NewGuid():N}", 30);
        using var client = await ClientFor("assign-empty@test.com", "Admin");

        // Act
        var response = await client.PostAsJsonAsync($"/api/admin/roles/{role.Id}/permissions", new { permissionNames = Array.Empty<string>() });

        // Assert
        response.StatusCode.ShouldBe(HttpStatusCode.OK);
        DbContext.ChangeTracker.Clear();
        (await DbContext.RolePermissions.AsNoTracking().AnyAsync(row => row.RoleId == role.Id)).ShouldBeFalse();
    }

    [Fact(DisplayName = "When the permission name is unknown, POST /api/admin/roles/{id}/permissions adds no row.")]
    public async Task AssignPermissions_UnknownName_AddsNoRow()
    {
        // Arrange
        await ResetStateAsync();
        var role = await AclIntegrationUsers.AddRole(DbContext, $"Unknown{Guid.NewGuid():N}", 30);
        using var client = await ClientFor("assign-unknown@test.com", "Admin");

        // Act
        var response = await client.PostAsJsonAsync($"/api/admin/roles/{role.Id}/permissions", new { permissionNames = new[] { "not.a.real.permission" } });

        // Assert
        response.StatusCode.ShouldBe(HttpStatusCode.OK);
        DbContext.ChangeTracker.Clear();
        (await DbContext.RolePermissions.AsNoTracking().AnyAsync(row => row.RoleId == role.Id)).ShouldBeFalse();
    }

    [Fact(DisplayName = "When the role id is unknown, POST /api/admin/roles/{id}/permissions returns Forbidden.")]
    public async Task AssignPermissions_UnknownRole_ReturnsForbidden()
    {
        // Arrange
        await ResetStateAsync();
        using var client = await ClientFor("assign-miss@test.com", "Admin");

        // Act
        var response = await client.PostAsJsonAsync($"/api/admin/roles/{Guid.NewGuid()}/permissions", new { permissionNames = new[] { "model.view.public" } });

        // Assert
        response.StatusCode.ShouldBe(HttpStatusCode.Forbidden);
    }

    [Fact(DisplayName = "When the body omits permission names, POST /api/admin/roles/{id}/permissions returns BadRequest.")]
    public async Task AssignPermissions_NullNames_ReturnsBadRequest()
    {
        // Arrange
        await ResetStateAsync();
        var role = await AclIntegrationUsers.AddRole(DbContext, $"Null{Guid.NewGuid():N}", 30);
        using var client = await ClientFor("assign-null@test.com", "Admin");

        // Act
        var response = await client.PostAsJsonAsync($"/api/admin/roles/{role.Id}/permissions", new { permissionNames = (string[]?)null });

        // Assert
        response.StatusCode.ShouldBe(HttpStatusCode.BadRequest);
    }
}
