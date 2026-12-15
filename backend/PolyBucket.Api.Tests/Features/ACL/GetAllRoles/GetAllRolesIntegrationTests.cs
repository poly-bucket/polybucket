using System.Net;
using System.Net.Http.Json;
using PolyBucket.Api.Features.ACL.Domain;
using PolyBucket.Api.Tests;
using PolyBucket.Api.Tests.Features.ACL;
using Shouldly;
using Xunit;

namespace PolyBucket.Api.Tests.Features.ACL.GetAllRoles;

[Collection("TestCollection")]
public class GetAllRolesIntegrationTests : AclIntegrationTest
{
    public GetAllRolesIntegrationTests(TestCollectionFixture testFixture) : base(testFixture)
    {
    }

    [Fact(DisplayName = "When the caller is anonymous, GET /api/admin/roles returns Unauthorized.")]
    public async Task GetAllRoles_Anonymous_ReturnsUnauthorized()
    {
        // Arrange
        await ResetStateAsync();
        using var client = Factory.CreateClient();

        // Act
        var response = await client.GetAsync("/api/admin/roles");

        // Assert
        response.StatusCode.ShouldBe(HttpStatusCode.Unauthorized);
    }

    [Fact(DisplayName = "When the caller lacks manage-roles, GET /api/admin/roles returns Forbidden.")]
    public async Task GetAllRoles_User_ReturnsForbidden()
    {
        // Arrange
        await ResetStateAsync();
        using var client = await ClientFor("roles-user@test.com", "User");

        // Act
        var response = await client.GetAsync("/api/admin/roles");

        // Assert
        response.StatusCode.ShouldBe(HttpStatusCode.Forbidden);
    }

    [Fact(DisplayName = "When the caller is an admin, GET /api/admin/roles returns Ok.")]
    public async Task GetAllRoles_Admin_ReturnsOk()
    {
        // Arrange
        await ResetStateAsync();
        using var client = await ClientFor("roles-admin@test.com", "Admin");

        // Act
        var response = await client.GetAsync("/api/admin/roles");

        // Assert
        response.StatusCode.ShouldBe(HttpStatusCode.OK);
    }

    [Fact(DisplayName = "When manage-roles exists only on an extra role, GET /api/admin/roles returns Ok.")]
    public async Task GetAllRoles_ExtraRolePermission_ReturnsOk()
    {
        // Arrange
        await ResetStateAsync();
        var caller = await CreateTestUser("roles-extra@test.com", Password);
        var bare = await AclIntegrationUsers.AddRole(DbContext, $"Bare{Guid.NewGuid():N}", 10);
        await AclIntegrationUsers.SetPrimaryRole(DbContext, caller.Id, bare.Id);
        using var deniedClient = await AuthorizedClient("roles-extra@test.com");
        var denied = await deniedClient.GetAsync("/api/admin/roles");
        denied.StatusCode.ShouldBe(HttpStatusCode.Forbidden);
        var editors = await AclIntegrationUsers.AddRole(DbContext, $"Editors{Guid.NewGuid():N}", 20);
        await AclIntegrationUsers.Grant(DbContext, editors.Id, PermissionConstants.ADMIN_MANAGE_ROLES);
        DbContext.UserRoles.Add(new UserRole { UserId = caller.Id, RoleId = editors.Id });
        await DbContext.SaveChangesAsync();

        // Act
        using var allowedClient = await AuthorizedClient("roles-extra@test.com");
        var allowed = await allowedClient.GetAsync("/api/admin/roles");

        // Assert
        allowed.StatusCode.ShouldBe(HttpStatusCode.OK);
    }

    [Fact(DisplayName = "When page and page size are out of range, GET /api/admin/roles clamps them.")]
    public async Task GetAllRoles_OutOfRangePaging_Clamps()
    {
        // Arrange
        await ResetStateAsync();
        using var client = await ClientFor("roles-page@test.com", "Admin");

        // Act
        var low = await client.GetFromJsonAsync<RoleListResponse>("/api/admin/roles?page=0&pageSize=0");
        var high = await client.GetFromJsonAsync<RoleListResponse>("/api/admin/roles?pageSize=101");

        // Assert
        low.ShouldNotBeNull();
        low.Pagination.Page.ShouldBe(1);
        low.Pagination.PageSize.ShouldBe(10);
        high.ShouldNotBeNull();
        high.Pagination.PageSize.ShouldBe(10);
    }

    [Fact(DisplayName = "When a search term matches a description, GET /api/admin/roles ignores case.")]
    public async Task GetAllRoles_Search_MatchesDescription()
    {
        // Arrange
        await ResetStateAsync();
        var name = $"Find{Guid.NewGuid():N}";
        await AclIntegrationUsers.AddRole(DbContext, name, 15, description: "Zelda notebook");
        using var client = await ClientFor("roles-search@test.com", "Admin");

        // Act
        var result = await client.GetFromJsonAsync<RoleListResponse>($"/api/admin/roles?searchTerm=ZELDA&pageSize=100");

        // Assert
        result.ShouldNotBeNull();
        result.Roles.ShouldContain(role => role.Name == name);
    }

    [Fact(DisplayName = "When roles are sorted by name, GET /api/admin/roles returns ascending names.")]
    public async Task GetAllRoles_SortByName_ReturnsAscendingNames()
    {
        // Arrange
        await ResetStateAsync();
        var suffix = Guid.NewGuid().ToString("N");
        await AclIntegrationUsers.AddRole(DbContext, $"Aaa{suffix}", 15);
        await AclIntegrationUsers.AddRole(DbContext, $"Zzz{suffix}", 16);
        using var client = await ClientFor("roles-sort@test.com", "Admin");

        // Act
        var result = await client.GetFromJsonAsync<RoleListResponse>("/api/admin/roles?sortBy=name&sortDescending=false&pageSize=100");

        // Assert
        result.ShouldNotBeNull();
        var names = result.Roles.Select(role => role.Name).ToList();
        names.IndexOf($"Aaa{suffix}").ShouldBeLessThan(names.IndexOf($"Zzz{suffix}"));
    }

    [Fact(DisplayName = "When a role is inactive, GET /api/admin/roles still returns it.")]
    public async Task GetAllRoles_InactiveRole_IsIncluded()
    {
        // Arrange
        await ResetStateAsync();
        var name = $"Idle{Guid.NewGuid():N}";
        await AclIntegrationUsers.AddRole(DbContext, name, 12, isActive: false);
        using var client = await ClientFor("roles-idle@test.com", "Admin");

        // Act
        var result = await client.GetFromJsonAsync<RoleListResponse>("/api/admin/roles?pageSize=100");

        // Assert
        result.ShouldNotBeNull();
        result.Roles.ShouldContain(role => role.Name == name && role.IsActive == false);
    }
}
