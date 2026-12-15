using System.Net;
using System.Net.Http.Json;
using Microsoft.EntityFrameworkCore;
using PolyBucket.Api.Tests;
using PolyBucket.Api.Tests.Features.ACL;
using Shouldly;
using Xunit;

namespace PolyBucket.Api.Tests.Features.ACL.DeleteRole;

[Collection("TestCollection")]
public class DeleteRoleIntegrationTests : AclIntegrationTest
{
    public DeleteRoleIntegrationTests(TestCollectionFixture testFixture) : base(testFixture)
    {
    }

    [Fact(DisplayName = "When the caller is anonymous, DELETE /api/admin/roles/{id} returns Unauthorized.")]
    public async Task DeleteRole_Anonymous_ReturnsUnauthorized()
    {
        // Arrange
        await ResetStateAsync();
        using var client = Factory.CreateClient();

        // Act
        var response = await client.DeleteAsync($"/api/admin/roles/{Guid.NewGuid()}");

        // Assert
        response.StatusCode.ShouldBe(HttpStatusCode.Unauthorized);
    }

    [Fact(DisplayName = "When the caller lacks manage-roles, DELETE /api/admin/roles/{id} returns Forbidden.")]
    public async Task DeleteRole_User_ReturnsForbidden()
    {
        // Arrange
        await ResetStateAsync();
        var role = await AclIntegrationUsers.AddRole(DbContext, $"Del{Guid.NewGuid():N}", 30);
        using var client = await ClientFor("delete-user@test.com", "User");

        // Act
        var response = await client.DeleteAsync($"/api/admin/roles/{role.Id}");

        // Assert
        response.StatusCode.ShouldBe(HttpStatusCode.Forbidden);
    }

    [Fact(DisplayName = "When a custom role has no users, DELETE /api/admin/roles/{id} removes it.")]
    public async Task DeleteRole_CustomRole_ReturnsNoContent()
    {
        // Arrange
        await ResetStateAsync();
        var role = await AclIntegrationUsers.AddRole(DbContext, $"Gone{Guid.NewGuid():N}", 30);
        using var client = await ClientFor("delete-admin@test.com", "Admin");

        // Act
        var response = await client.DeleteAsync($"/api/admin/roles/{role.Id}");

        // Assert
        response.StatusCode.ShouldBe(HttpStatusCode.NoContent);
        DbContext.ChangeTracker.Clear();
        (await DbContext.Roles.AsNoTracking().AnyAsync(item => item.Id == role.Id)).ShouldBeFalse();
    }

    [Fact(DisplayName = "When the Admin role cannot be deleted, DELETE /api/admin/roles/{id} returns Forbidden.")]
    public async Task DeleteRole_AdminRole_ReturnsForbidden()
    {
        // Arrange
        await ResetStateAsync();
        var admin = await AclIntegrationUsers.RequireRole(DbContext, "Admin");
        var original = admin.CanBeDeleted;
        admin.CanBeDeleted = false;
        await DbContext.SaveChangesAsync();
        using var client = await ClientFor("delete-admin-role@test.com", "Admin");

        // Act
        var response = await client.DeleteAsync($"/api/admin/roles/{admin.Id}");

        // Assert
        response.StatusCode.ShouldBe(HttpStatusCode.Forbidden);
        DbContext.ChangeTracker.Clear();
        var stored = await DbContext.Roles.FirstAsync(item => item.Id == admin.Id);
        stored.CanBeDeleted = original;
        await DbContext.SaveChangesAsync();
    }

    [Fact(DisplayName = "When a system role cannot be deleted, DELETE /api/admin/roles/{id} returns BadRequest.")]
    public async Task DeleteRole_SystemRole_ReturnsBadRequest()
    {
        // Arrange
        await ResetStateAsync();
        var role = await AclIntegrationUsers.AddRole(DbContext, $"Lock{Guid.NewGuid():N}", 30, isSystem: true, canBeDeleted: false);
        using var client = await ClientFor("delete-lock@test.com", "Admin");

        // Act
        var response = await client.DeleteAsync($"/api/admin/roles/{role.Id}");

        // Assert
        response.StatusCode.ShouldBe(HttpStatusCode.BadRequest);
        (await response.Content.ReadAsStringAsync()).ShouldContain("System roles cannot be deleted");
    }

    [Fact(DisplayName = "When the role has a user, DELETE /api/admin/roles/{id} returns BadRequest.")]
    public async Task DeleteRole_HasUsers_ReturnsBadRequest()
    {
        // Arrange
        await ResetStateAsync();
        var role = await AclIntegrationUsers.AddRole(DbContext, $"Busy{Guid.NewGuid():N}", 30);
        var user = await CreateTestUser("delete-busy-user@test.com", Password);
        await AclIntegrationUsers.SetPrimaryRole(DbContext, user.Id, role.Id);
        using var client = await ClientFor("delete-busy@test.com", "Admin");

        // Act
        var response = await client.DeleteAsync($"/api/admin/roles/{role.Id}");

        // Assert
        response.StatusCode.ShouldBe(HttpStatusCode.BadRequest);
        (await response.Content.ReadAsStringAsync()).ShouldContain("Cannot delete role that has assigned users");
    }

    [Fact(DisplayName = "When the role id is unknown, DELETE /api/admin/roles/{id} returns Forbidden.")]
    public async Task DeleteRole_UnknownId_ReturnsForbidden()
    {
        // Arrange
        await ResetStateAsync();
        using var client = await ClientFor("delete-miss@test.com", "Admin");

        // Act
        var response = await client.DeleteAsync($"/api/admin/roles/{Guid.NewGuid()}");

        // Assert
        response.StatusCode.ShouldBe(HttpStatusCode.Forbidden);
    }
}
