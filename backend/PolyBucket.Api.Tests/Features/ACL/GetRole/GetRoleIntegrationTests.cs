using System.Net;
using System.Net.Http.Json;
using PolyBucket.Api.Tests;
using PolyBucket.Api.Tests.Features.ACL;
using Shouldly;
using Xunit;

namespace PolyBucket.Api.Tests.Features.ACL.GetRole;

[Collection("TestCollection")]
public class GetRoleIntegrationTests : AclIntegrationTest
{
    public GetRoleIntegrationTests(TestCollectionFixture testFixture) : base(testFixture)
    {
    }

    [Fact(DisplayName = "When the caller is anonymous, GET /api/admin/roles/{id} returns Unauthorized.")]
    public async Task GetRole_Anonymous_ReturnsUnauthorized()
    {
        // Arrange
        await ResetStateAsync();
        using var client = Factory.CreateClient();

        // Act
        var response = await client.GetAsync($"/api/admin/roles/{Guid.NewGuid()}");

        // Assert
        response.StatusCode.ShouldBe(HttpStatusCode.Unauthorized);
    }

    [Fact(DisplayName = "When the caller lacks manage-roles, GET /api/admin/roles/{id} returns Forbidden.")]
    public async Task GetRole_User_ReturnsForbidden()
    {
        // Arrange
        await ResetStateAsync();
        var admin = await AclIntegrationUsers.RequireRole(DbContext, "Admin");
        using var client = await ClientFor("getrole-user@test.com", "User");

        // Act
        var response = await client.GetAsync($"/api/admin/roles/{admin.Id}");

        // Assert
        response.StatusCode.ShouldBe(HttpStatusCode.Forbidden);
    }

    [Fact(DisplayName = "When the role exists, GET /api/admin/roles/{id} returns its permissions.")]
    public async Task GetRole_Found_ReturnsPermissions()
    {
        // Arrange
        await ResetStateAsync();
        var role = await AclIntegrationUsers.AddRole(DbContext, $"Read{Guid.NewGuid():N}", 30);
        var permission = await AclIntegrationUsers.EnsurePermission(DbContext, $"read.view.{Guid.NewGuid():N}");
        await AclIntegrationUsers.Grant(DbContext, role.Id, permission.Name);
        using var client = await ClientFor("getrole-admin@test.com", "Admin");

        // Act
        var result = await client.GetFromJsonAsync<RoleItem>($"/api/admin/roles/{role.Id}");

        // Assert
        result.ShouldNotBeNull();
        result.Name.ShouldBe(role.Name);
        result.Permissions.ShouldContain(permission.Name);
    }

    [Fact(DisplayName = "When the role id is unknown, GET /api/admin/roles/{id} returns NotFound.")]
    public async Task GetRole_UnknownId_ReturnsNotFound()
    {
        // Arrange
        await ResetStateAsync();
        using var client = await ClientFor("getrole-miss@test.com", "Admin");

        // Act
        var response = await client.GetAsync($"/api/admin/roles/{Guid.NewGuid()}");

        // Assert
        response.StatusCode.ShouldBe(HttpStatusCode.NotFound);
    }
}
