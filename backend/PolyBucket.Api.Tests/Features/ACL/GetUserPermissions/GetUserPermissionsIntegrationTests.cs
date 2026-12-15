using System.Net;
using System.Net.Http.Json;
using PolyBucket.Api.Features.ACL.Domain;
using PolyBucket.Api.Tests;
using PolyBucket.Api.Tests.Features.ACL;
using Shouldly;
using Xunit;

namespace PolyBucket.Api.Tests.Features.ACL.GetUserPermissions;

[Collection("TestCollection")]
public class GetUserPermissionsIntegrationTests : AclIntegrationTest
{
    public GetUserPermissionsIntegrationTests(TestCollectionFixture testFixture) : base(testFixture)
    {
    }

    [Fact(DisplayName = "When the caller is anonymous, GET user permissions returns Unauthorized.")]
    public async Task GetUserPermissions_Anonymous_ReturnsUnauthorized()
    {
        // Arrange
        await ResetStateAsync();
        using var client = Factory.CreateClient();

        // Act
        var response = await client.GetAsync($"/api/admin/user-permissions/{Guid.NewGuid()}/permissions");

        // Assert
        response.StatusCode.ShouldBe(HttpStatusCode.Unauthorized);
    }

    [Fact(DisplayName = "When the caller lacks view-user-details, GET user permissions returns Forbidden.")]
    public async Task GetUserPermissions_User_ReturnsForbidden()
    {
        // Arrange
        await ResetStateAsync();
        var target = await CreateTestUser("read-perms-target-deny@test.com", Password);
        using var client = await ClientFor("read-perms-user@test.com", "User");

        // Act
        var response = await client.GetAsync($"/api/admin/user-permissions/{target.Id}/permissions");

        // Assert
        response.StatusCode.ShouldBe(HttpStatusCode.Forbidden);
    }

    [Fact(DisplayName = "When view-user-details is on an extra role, GET user permissions returns Ok.")]
    public async Task GetUserPermissions_ExtraRolePermission_ReturnsOk()
    {
        // Arrange
        await ResetStateAsync();
        var caller = await CreateTestUser("read-perms-extra@test.com", Password);
        var bare = await AclIntegrationUsers.AddRole(DbContext, $"Bare{Guid.NewGuid():N}", 10);
        await AclIntegrationUsers.SetPrimaryRole(DbContext, caller.Id, bare.Id);
        using var deniedClient = await AuthorizedClient("read-perms-extra@test.com");
        var denied = await deniedClient.GetAsync($"/api/admin/user-permissions/{caller.Id}/permissions");
        denied.StatusCode.ShouldBe(HttpStatusCode.Forbidden);
        var readers = await AclIntegrationUsers.AddRole(DbContext, $"Readers{Guid.NewGuid():N}", 40);
        await AclIntegrationUsers.Grant(DbContext, readers.Id, PermissionConstants.ADMIN_VIEW_USER_DETAILS);
        DbContext.UserRoles.Add(new UserRole { UserId = caller.Id, RoleId = readers.Id });
        await DbContext.SaveChangesAsync();

        // Act
        using var allowedClient = await AuthorizedClient("read-perms-extra@test.com");
        var allowed = await allowedClient.GetAsync($"/api/admin/user-permissions/{caller.Id}/permissions");

        // Assert
        allowed.StatusCode.ShouldBe(HttpStatusCode.OK);
    }

    [Fact(DisplayName = "When an admin reads a user, grant, deny, and expired overrides follow the effective list.")]
    public async Task GetUserPermissions_Overrides_ShapeTheEffectiveList()
    {
        // Arrange
        await ResetStateAsync();
        var suffix = Guid.NewGuid().ToString("N");
        var roleGrant = $"probe.role.{suffix}";
        var userGrant = $"probe.user.{suffix}";
        var expiredGrant = $"probe.expired.{suffix}";
        var target = await CreateTestUser($"read-perms-{suffix}@test.com", Password);
        var role = await AclIntegrationUsers.AddRole(DbContext, $"Probe{suffix}", 40);
        await AclIntegrationUsers.Grant(DbContext, role.Id, roleGrant);
        await AclIntegrationUsers.SetPrimaryRole(DbContext, target.Id, role.Id);
        await AclIntegrationUsers.AddOverride(DbContext, target.Id, roleGrant, false, null, target.Id);
        await AclIntegrationUsers.AddOverride(DbContext, target.Id, userGrant, true, DateTime.UtcNow.AddDays(1), target.Id);
        await AclIntegrationUsers.AddOverride(DbContext, target.Id, expiredGrant, true, DateTime.UtcNow.AddMinutes(-10), target.Id);
        using var client = await ClientFor("read-perms-admin@test.com", "Admin");

        // Act
        var body = await client.GetFromJsonAsync<PermissionsBody>($"/api/admin/user-permissions/{target.Id}/permissions");

        // Assert
        body.ShouldNotBeNull();
        body.EffectivePermissions.ShouldContain(userGrant);
        body.EffectivePermissions.ShouldNotContain(roleGrant);
        body.EffectivePermissions.ShouldNotContain(expiredGrant);
        body.PermissionOverrides.ShouldContain(item => item.PermissionName == expiredGrant);
    }

    [Fact(DisplayName = "When the user id is unknown, GET user permissions returns NotFound.")]
    public async Task GetUserPermissions_UnknownUser_ReturnsNotFound()
    {
        // Arrange
        await ResetStateAsync();
        using var client = await ClientFor("read-perms-miss@test.com", "Admin");

        // Act
        var response = await client.GetAsync($"/api/admin/user-permissions/{Guid.NewGuid()}/permissions");

        // Assert
        response.StatusCode.ShouldBe(HttpStatusCode.NotFound);
    }
}
