using System.Net;
using System.Net.Http.Json;
using Microsoft.EntityFrameworkCore;
using PolyBucket.Api.Tests;
using PolyBucket.Api.Tests.Features.ACL;
using Shouldly;
using Xunit;

namespace PolyBucket.Api.Tests.Features.ACL.RemovePermissionsFromRole;

[Collection("TestCollection")]
public class RemovePermissionsFromRoleIntegrationTests : AclIntegrationTest
{
    public RemovePermissionsFromRoleIntegrationTests(TestCollectionFixture testFixture) : base(testFixture)
    {
    }

    [Fact(DisplayName = "When the caller is anonymous, DELETE /api/admin/roles/{id}/permissions returns Unauthorized.")]
    public async Task RemovePermissions_Anonymous_ReturnsUnauthorized()
    {
        // Arrange
        await ResetStateAsync();
        using var client = Factory.CreateClient();

        // Act
        var response = await Send(client, Guid.NewGuid(), new[] { "model.view.public" });

        // Assert
        response.StatusCode.ShouldBe(HttpStatusCode.Unauthorized);
    }

    [Fact(DisplayName = "When the caller lacks manage-roles, DELETE /api/admin/roles/{id}/permissions returns Forbidden.")]
    public async Task RemovePermissions_User_ReturnsForbidden()
    {
        // Arrange
        await ResetStateAsync();
        var role = await AclIntegrationUsers.AddRole(DbContext, $"Remove{Guid.NewGuid():N}", 30);
        using var client = await ClientFor("remove-user@test.com", "User");

        // Act
        var response = await Send(client, role.Id, new[] { "model.view.public" });

        // Assert
        response.StatusCode.ShouldBe(HttpStatusCode.Forbidden);
    }

    [Fact(DisplayName = "When a granted permission is removed, IsGranted becomes false and the row stays.")]
    public async Task RemovePermissions_Granted_ClearsIsGranted()
    {
        // Arrange
        await ResetStateAsync();
        var role = await AclIntegrationUsers.AddRole(DbContext, $"Strip{Guid.NewGuid():N}", 30);
        var permission = await AclIntegrationUsers.EnsurePermission(DbContext, $"remove.once.{Guid.NewGuid():N}");
        await AclIntegrationUsers.Grant(DbContext, role.Id, permission.Name);
        using var client = await ClientFor("remove-admin@test.com", "Admin");

        // Act
        var response = await Send(client, role.Id, new[] { permission.Name });

        // Assert
        response.StatusCode.ShouldBe(HttpStatusCode.OK);
        DbContext.ChangeTracker.Clear();
        var row = await DbContext.RolePermissions.AsNoTracking().SingleAsync(item => item.RoleId == role.Id && item.PermissionId == permission.Id);
        row.IsGranted.ShouldBeFalse();
    }

    [Fact(DisplayName = "When the permission is not on the role, DELETE /api/admin/roles/{id}/permissions returns Ok.")]
    public async Task RemovePermissions_MissingName_ReturnsOk()
    {
        // Arrange
        await ResetStateAsync();
        var role = await AclIntegrationUsers.AddRole(DbContext, $"Skip{Guid.NewGuid():N}", 30);
        using var client = await ClientFor("remove-skip@test.com", "Admin");

        // Act
        var response = await Send(client, role.Id, new[] { "not.a.real.permission" });

        // Assert
        response.StatusCode.ShouldBe(HttpStatusCode.OK);
    }

    [Fact(DisplayName = "When the permission list is empty, DELETE /api/admin/roles/{id}/permissions returns Ok.")]
    public async Task RemovePermissions_EmptyList_ReturnsOk()
    {
        // Arrange
        await ResetStateAsync();
        var role = await AclIntegrationUsers.AddRole(DbContext, $"None{Guid.NewGuid():N}", 30);
        using var client = await ClientFor("remove-empty@test.com", "Admin");

        // Act
        var response = await Send(client, role.Id, Array.Empty<string>());

        // Assert
        response.StatusCode.ShouldBe(HttpStatusCode.OK);
    }

    private static Task<HttpResponseMessage> Send(HttpClient client, Guid roleId, string[] names)
    {
        var request = new HttpRequestMessage(HttpMethod.Delete, $"/api/admin/roles/{roleId}/permissions")
        {
            Content = JsonContent.Create(new { permissionNames = names })
        };
        return client.SendAsync(request);
    }
}
