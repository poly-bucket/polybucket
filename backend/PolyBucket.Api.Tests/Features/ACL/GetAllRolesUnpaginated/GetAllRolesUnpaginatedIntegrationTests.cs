using System.Net;
using System.Net.Http.Json;
using PolyBucket.Api.Tests;
using PolyBucket.Api.Tests.Features.ACL;
using Shouldly;
using Xunit;

namespace PolyBucket.Api.Tests.Features.ACL.GetAllRolesUnpaginated;

[Collection("TestCollection")]
public class GetAllRolesUnpaginatedIntegrationTests : AclIntegrationTest
{
    public GetAllRolesUnpaginatedIntegrationTests(TestCollectionFixture testFixture) : base(testFixture)
    {
    }

    [Fact(DisplayName = "When the caller is anonymous, GET /api/admin/roles/unpaginated returns Unauthorized.")]
    public async Task GetAllRolesUnpaginated_Anonymous_ReturnsUnauthorized()
    {
        // Arrange
        await ResetStateAsync();
        using var client = Factory.CreateClient();

        // Act
        var response = await client.GetAsync("/api/admin/roles/unpaginated");

        // Assert
        response.StatusCode.ShouldBe(HttpStatusCode.Unauthorized);
    }

    [Fact(DisplayName = "When the caller lacks manage-roles, GET /api/admin/roles/unpaginated returns Forbidden.")]
    public async Task GetAllRolesUnpaginated_User_ReturnsForbidden()
    {
        // Arrange
        await ResetStateAsync();
        using var client = await ClientFor("unpaged-user@test.com", "User");

        // Act
        var response = await client.GetAsync("/api/admin/roles/unpaginated");

        // Assert
        response.StatusCode.ShouldBe(HttpStatusCode.Forbidden);
    }

    [Fact(DisplayName = "When an admin lists roles, the payload includes seeded roles, permissions, and user count.")]
    public async Task GetAllRolesUnpaginated_Admin_ReturnsRolesWithCounts()
    {
        // Arrange
        await ResetStateAsync();
        var role = await AclIntegrationUsers.AddRole(DbContext, $"Counted{Guid.NewGuid():N}", 30);
        var permission = await AclIntegrationUsers.EnsurePermission(DbContext, $"counted.view.{Guid.NewGuid():N}");
        await AclIntegrationUsers.Grant(DbContext, role.Id, permission.Name);
        var member = await CreateTestUser("unpaged-member@test.com", Password);
        await AclIntegrationUsers.SetPrimaryRole(DbContext, member.Id, role.Id);
        using var client = await ClientFor("unpaged-admin@test.com", "Admin");

        // Act
        var result = await client.GetFromJsonAsync<List<RoleItem>>("/api/admin/roles/unpaginated");

        // Assert
        result.ShouldNotBeNull();
        result.ShouldContain(item => item.Name == "Admin");
        result.ShouldContain(item => item.Name == "User");
        result.ShouldContain(item => item.Name == "Moderator");
        var counted = result.Single(item => item.Name == role.Name);
        counted.Permissions.ShouldContain(permission.Name);
        counted.UserCount.ShouldBe(1);
    }
}
