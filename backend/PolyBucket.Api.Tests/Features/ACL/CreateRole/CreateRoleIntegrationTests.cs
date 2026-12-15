using System.Net;
using System.Net.Http.Json;
using Microsoft.EntityFrameworkCore;
using PolyBucket.Api.Tests;
using PolyBucket.Api.Tests.Features.ACL;
using Shouldly;
using Xunit;

namespace PolyBucket.Api.Tests.Features.ACL.CreateRole;

[Collection("TestCollection")]
public class CreateRoleIntegrationTests : AclIntegrationTest
{
    public CreateRoleIntegrationTests(TestCollectionFixture testFixture) : base(testFixture)
    {
    }

    [Fact(DisplayName = "When the caller is anonymous, POST /api/admin/roles returns Unauthorized.")]
    public async Task CreateRole_Anonymous_ReturnsUnauthorized()
    {
        // Arrange
        await ResetStateAsync();
        using var client = Factory.CreateClient();

        // Act
        var response = await client.PostAsJsonAsync("/api/admin/roles", Body("Anon"));

        // Assert
        response.StatusCode.ShouldBe(HttpStatusCode.Unauthorized);
    }

    [Fact(DisplayName = "When the caller lacks manage-roles, POST /api/admin/roles returns Forbidden.")]
    public async Task CreateRole_User_ReturnsForbidden()
    {
        // Arrange
        await ResetStateAsync();
        using var client = await ClientFor("create-user@test.com", "User");

        // Act
        var response = await client.PostAsJsonAsync("/api/admin/roles", Body("Denied"));

        // Assert
        response.StatusCode.ShouldBe(HttpStatusCode.Forbidden);
    }

    [Fact(DisplayName = "When an admin creates a role, the role row is stored.")]
    public async Task CreateRole_Admin_PersistsRole()
    {
        // Arrange
        await ResetStateAsync();
        var name = $"New{Guid.NewGuid():N}"[..12];
        using var client = await ClientFor("create-admin@test.com", "Admin");

        // Act
        var response = await client.PostAsJsonAsync("/api/admin/roles", Body(name));

        // Assert
        response.StatusCode.ShouldBe(HttpStatusCode.Created);
        DbContext.ChangeTracker.Clear();
        (await DbContext.Roles.AsNoTracking().AnyAsync(role => role.Name == name)).ShouldBeTrue();
    }

    [Fact(DisplayName = "When the role name exists, POST /api/admin/roles returns BadRequest.")]
    public async Task CreateRole_DuplicateName_ReturnsBadRequest()
    {
        // Arrange
        await ResetStateAsync();
        using var client = await ClientFor("create-dup@test.com", "Admin");

        // Act
        var response = await client.PostAsJsonAsync("/api/admin/roles", Body("User"));

        // Assert
        response.StatusCode.ShouldBe(HttpStatusCode.BadRequest);
        (await response.Content.ReadAsStringAsync()).ShouldContain("already exists");
    }

    [Fact(DisplayName = "When the child priority is not below the parent, POST /api/admin/roles returns BadRequest.")]
    public async Task CreateRole_BadHierarchy_ReturnsBadRequest()
    {
        // Arrange
        await ResetStateAsync();
        var parent = await AclIntegrationUsers.RequireRole(DbContext, "Admin");
        using var client = await ClientFor("create-rank@test.com", "Admin");

        // Act
        var response = await client.PostAsJsonAsync("/api/admin/roles", Body($"Kid{Guid.NewGuid():N}"[..12], parent.Id, parent.Priority));

        // Assert
        response.StatusCode.ShouldBe(HttpStatusCode.BadRequest);
        (await response.Content.ReadAsStringAsync()).ShouldContain("Invalid role hierarchy");
    }

    [Fact(DisplayName = "When the name, priority, or color is invalid, POST /api/admin/roles returns BadRequest.")]
    public async Task CreateRole_InvalidFields_ReturnBadRequest()
    {
        // Arrange
        await ResetStateAsync();
        using var client = await ClientFor("create-bad@test.com", "Admin");

        // Act
        var shortName = await client.PostAsJsonAsync("/api/admin/roles", Body("A"));
        var lowPriority = await client.PostAsJsonAsync("/api/admin/roles", Body("OkName", priority: 0));
        var highPriority = await client.PostAsJsonAsync("/api/admin/roles", Body("OkName2", priority: 1000));
        var badColor = await client.PostAsJsonAsync("/api/admin/roles", Body("OkName3", color: "blue"));

        // Assert
        shortName.StatusCode.ShouldBe(HttpStatusCode.BadRequest);
        lowPriority.StatusCode.ShouldBe(HttpStatusCode.BadRequest);
        highPriority.StatusCode.ShouldBe(HttpStatusCode.BadRequest);
        badColor.StatusCode.ShouldBe(HttpStatusCode.BadRequest);
    }

    [Fact(DisplayName = "When initial permissions include a known name, the role permission is granted.")]
    public async Task CreateRole_KnownPermission_GrantsIt()
    {
        // Arrange
        await ResetStateAsync();
        var permission = await AclIntegrationUsers.EnsurePermission(DbContext, $"custom.view.{Guid.NewGuid():N}");
        var name = $"Perm{Guid.NewGuid():N}"[..12];
        using var client = await ClientFor("create-perm@test.com", "Admin");

        // Act
        var response = await client.PostAsJsonAsync("/api/admin/roles", Body(name, initialPermissions: new[] { permission.Name }));

        // Assert
        response.StatusCode.ShouldBe(HttpStatusCode.Created);
        DbContext.ChangeTracker.Clear();
        var role = await DbContext.Roles.AsNoTracking().FirstAsync(item => item.Name == name);
        var granted = await DbContext.RolePermissions.AsNoTracking()
            .AnyAsync(row => row.RoleId == role.Id && row.PermissionId == permission.Id && row.IsGranted);
        granted.ShouldBeTrue();
    }

    [Fact(DisplayName = "When an initial permission name is unknown, the role is still stored.")]
    public async Task CreateRole_UnknownPermission_StoresRoleWithoutRow()
    {
        // Arrange
        await ResetStateAsync();
        var name = $"Miss{Guid.NewGuid():N}"[..12];
        using var client = await ClientFor("create-miss@test.com", "Admin");

        // Act
        var response = await client.PostAsJsonAsync("/api/admin/roles", Body(name, initialPermissions: new[] { "not.a.real.permission" }));

        // Assert
        response.StatusCode.ShouldBe(HttpStatusCode.Created);
        DbContext.ChangeTracker.Clear();
        var role = await DbContext.Roles.AsNoTracking().FirstAsync(item => item.Name == name);
        (await DbContext.RolePermissions.AsNoTracking().AnyAsync(row => row.RoleId == role.Id)).ShouldBeFalse();
    }

    private static object Body(
        string name,
        Guid? parentRoleId = null,
        int? parentPriority = null,
        int priority = 40,
        string color = "#3B82F6",
        string[]? initialPermissions = null) => new
    {
        name,
        description = "Created in a test",
        priority = parentPriority ?? priority,
        parentRoleId,
        color,
        initialPermissions = initialPermissions ?? Array.Empty<string>()
    };
}
