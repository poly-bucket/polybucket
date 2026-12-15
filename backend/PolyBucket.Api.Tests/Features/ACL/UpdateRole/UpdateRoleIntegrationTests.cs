using System.Net;
using System.Net.Http.Json;
using Microsoft.EntityFrameworkCore;
using PolyBucket.Api.Features.ACL.Domain;
using PolyBucket.Api.Tests;
using PolyBucket.Api.Tests.Features.ACL;
using Shouldly;
using Xunit;

namespace PolyBucket.Api.Tests.Features.ACL.UpdateRole;

[Collection("TestCollection")]
public class UpdateRoleIntegrationTests : AclIntegrationTest
{
    public UpdateRoleIntegrationTests(TestCollectionFixture testFixture) : base(testFixture)
    {
    }

    [Fact(DisplayName = "When the caller is anonymous, PUT /api/admin/roles/{id} returns Unauthorized.")]
    public async Task UpdateRole_Anonymous_ReturnsUnauthorized()
    {
        // Arrange
        await ResetStateAsync();
        using var client = Factory.CreateClient();

        // Act
        var response = await client.PutAsJsonAsync($"/api/admin/roles/{Guid.NewGuid()}", new { priority = 20 });

        // Assert
        response.StatusCode.ShouldBe(HttpStatusCode.Unauthorized);
    }

    [Fact(DisplayName = "When the caller lacks manage-roles, PUT /api/admin/roles/{id} returns Forbidden.")]
    public async Task UpdateRole_User_ReturnsForbidden()
    {
        // Arrange
        await ResetStateAsync();
        var role = await AclIntegrationUsers.AddRole(DbContext, $"Edit{Guid.NewGuid():N}", 30);
        using var client = await ClientFor("update-user@test.com", "User");

        // Act
        var response = await client.PutAsJsonAsync($"/api/admin/roles/{role.Id}", new { priority = 20 });

        // Assert
        response.StatusCode.ShouldBe(HttpStatusCode.Forbidden);
    }

    [Fact(DisplayName = "When fields are omitted, PUT /api/admin/roles/{id} keeps the stored name and description.")]
    public async Task UpdateRole_OmittedFields_KeepStoredValues()
    {
        // Arrange
        await ResetStateAsync();
        var role = await AclIntegrationUsers.AddRole(DbContext, $"Keep{Guid.NewGuid():N}", 30, description: "Stay put");
        using var client = await ClientFor("update-admin@test.com", "Admin");

        // Act
        var response = await client.PutAsJsonAsync($"/api/admin/roles/{role.Id}", new { priority = 35 });

        // Assert
        response.StatusCode.ShouldBe(HttpStatusCode.OK);
        DbContext.ChangeTracker.Clear();
        var stored = await DbContext.Roles.AsNoTracking().FirstAsync(item => item.Id == role.Id);
        stored.Name.ShouldBe(role.Name);
        stored.Description.ShouldBe("Stay put");
        stored.Priority.ShouldBe(35);
    }

    [Fact(DisplayName = "When the name is taken, PUT /api/admin/roles/{id} returns BadRequest.")]
    public async Task UpdateRole_DuplicateName_ReturnsBadRequest()
    {
        // Arrange
        await ResetStateAsync();
        var role = await AclIntegrationUsers.AddRole(DbContext, $"Dup{Guid.NewGuid():N}", 30);
        using var client = await ClientFor("update-dup@test.com", "Admin");

        // Act
        var response = await client.PutAsJsonAsync($"/api/admin/roles/{role.Id}", new { name = "User" });

        // Assert
        response.StatusCode.ShouldBe(HttpStatusCode.BadRequest);
        (await response.Content.ReadAsStringAsync()).ShouldContain("already exists");
    }

    [Fact(DisplayName = "When the role id is unknown, PUT /api/admin/roles/{id} returns Forbidden.")]
    public async Task UpdateRole_UnknownId_ReturnsForbidden()
    {
        // Arrange
        await ResetStateAsync();
        using var client = await ClientFor("update-miss@test.com", "Admin");

        // Act
        var response = await client.PutAsJsonAsync($"/api/admin/roles/{Guid.NewGuid()}", new { priority = 20 });

        // Assert
        response.StatusCode.ShouldBe(HttpStatusCode.Forbidden);
    }

    [Fact(DisplayName = "When the color or priority is invalid, PUT /api/admin/roles/{id} returns BadRequest.")]
    public async Task UpdateRole_InvalidFields_ReturnBadRequest()
    {
        // Arrange
        await ResetStateAsync();
        var role = await AclIntegrationUsers.AddRole(DbContext, $"Bad{Guid.NewGuid():N}", 30);
        using var client = await ClientFor("update-bad@test.com", "Admin");

        // Act
        var color = await client.PutAsJsonAsync($"/api/admin/roles/{role.Id}", new { color = "blue" });
        var priority = await client.PutAsJsonAsync($"/api/admin/roles/{role.Id}", new { priority = 0 });

        // Assert
        color.StatusCode.ShouldBe(HttpStatusCode.BadRequest);
        priority.StatusCode.ShouldBe(HttpStatusCode.BadRequest);
    }

    [Fact(DisplayName = "When a non-admin priority is not above the target, PUT /api/admin/roles/{id} returns Forbidden.")]
    public async Task UpdateRole_LowerPriorityWithPermission_ReturnsForbidden()
    {
        // Arrange
        await ResetStateAsync();
        var actorRole = await AclIntegrationUsers.AddRole(DbContext, $"Low{Guid.NewGuid():N}", 10);
        await AclIntegrationUsers.Grant(DbContext, actorRole.Id, PermissionConstants.ADMIN_MANAGE_ROLES);
        var caller = await CreateTestUser("update-low@test.com", Password);
        await AclIntegrationUsers.SetPrimaryRole(DbContext, caller.Id, actorRole.Id);
        var target = await AclIntegrationUsers.AddRole(DbContext, $"High{Guid.NewGuid():N}", 80);
        using var client = await AuthorizedClient("update-low@test.com");

        // Act
        var response = await client.PutAsJsonAsync($"/api/admin/roles/{target.Id}", new { priority = 70 });

        // Assert
        response.StatusCode.ShouldBe(HttpStatusCode.Forbidden);
    }
}
