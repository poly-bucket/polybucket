using System.Net;
using System.Net.Http.Json;
using Microsoft.EntityFrameworkCore;
using PolyBucket.Api.Tests;
using PolyBucket.Api.Tests.Features.ACL;
using Shouldly;
using Xunit;

namespace PolyBucket.Api.Tests.Features.ACL.GetCurrentUserPermissions;

[Collection("TestCollection")]
public class GetCurrentUserPermissionsIntegrationTests : AclIntegrationTest
{
    public GetCurrentUserPermissionsIntegrationTests(TestCollectionFixture testFixture) : base(testFixture)
    {
    }

    [Fact(DisplayName = "When the caller is anonymous, GET me/permissions returns Unauthorized.")]
    public async Task GetCurrent_Anonymous_ReturnsUnauthorized()
    {
        // Arrange
        await ResetStateAsync();
        using var client = Factory.CreateClient();

        // Act
        var response = await client.GetAsync("/api/admin/user-permissions/me/permissions");

        // Assert
        response.StatusCode.ShouldBe(HttpStatusCode.Unauthorized);
    }

    [Fact(DisplayName = "When the caller has a role, GET me/permissions returns Ok.")]
    public async Task GetCurrent_WithRole_ReturnsOk()
    {
        // Arrange
        await ResetStateAsync();
        using var client = await ClientFor("me-user@test.com", "User");

        // Act
        var response = await client.GetAsync("/api/admin/user-permissions/me/permissions");

        // Assert
        response.StatusCode.ShouldBe(HttpStatusCode.OK);
    }

    [Fact(DisplayName = "When the caller has no role, GET me/permissions returns NotFound.")]
    public async Task GetCurrent_NoRole_ReturnsNotFound()
    {
        // Arrange
        await ResetStateAsync();
        var user = await CreateTestUser("me-norole@test.com", Password);
        using var client = await AuthorizedClient("me-norole@test.com");
        var tracked = await DbContext.Users.Include(item => item.UserRoles).FirstAsync(item => item.Id == user.Id);
        tracked.RoleId = null;
        DbContext.UserRoles.RemoveRange(tracked.UserRoles);
        await DbContext.SaveChangesAsync();

        // Act
        var response = await client.GetAsync("/api/admin/user-permissions/me/permissions");

        // Assert
        response.StatusCode.ShouldBe(HttpStatusCode.NotFound);
    }

    [Fact(DisplayName = "When overrides exist, GET me/permissions applies grant, deny, and expiry.")]
    public async Task GetCurrent_Overrides_ShapeTheEffectiveList()
    {
        // Arrange
        await ResetStateAsync();
        var suffix = Guid.NewGuid().ToString("N");
        var roleGrant = $"probe.role.{suffix}";
        var userGrant = $"probe.user.{suffix}";
        var expiredGrant = $"probe.expired.{suffix}";
        var user = await CreateTestUser($"me-overrides-{suffix}@test.com", Password);
        var role = await AclIntegrationUsers.AddRole(DbContext, $"Probe{suffix}", 40);
        await AclIntegrationUsers.Grant(DbContext, role.Id, roleGrant);
        await AclIntegrationUsers.SetPrimaryRole(DbContext, user.Id, role.Id);
        await AclIntegrationUsers.AddOverride(DbContext, user.Id, roleGrant, false, null, user.Id);
        await AclIntegrationUsers.AddOverride(DbContext, user.Id, userGrant, true, DateTime.UtcNow.AddDays(1), user.Id);
        await AclIntegrationUsers.AddOverride(DbContext, user.Id, expiredGrant, true, DateTime.UtcNow.AddMinutes(-10), user.Id);
        using var client = await AuthorizedClient($"me-overrides-{suffix}@test.com");

        // Act
        var body = await client.GetFromJsonAsync<PermissionsBody>("/api/admin/user-permissions/me/permissions");

        // Assert
        body.ShouldNotBeNull();
        body.EffectivePermissions.ShouldContain(userGrant);
        body.EffectivePermissions.ShouldNotContain(roleGrant);
        body.EffectivePermissions.ShouldNotContain(expiredGrant);
        body.PermissionOverrides.ShouldContain(item => item.PermissionName == roleGrant && item.IsGranted == false);
        body.PermissionOverrides.ShouldContain(item => item.PermissionName == userGrant);
        body.PermissionOverrides.ShouldContain(item => item.PermissionName == expiredGrant);
    }
}
