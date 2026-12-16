using System.Net;
using Microsoft.EntityFrameworkCore;
using PolyBucket.Api.Features.ACL.Domain;
using PolyBucket.Api.Tests.Features.ACL;
using PolyBucket.Api.Tests.Features.Authentication;
using PolyBucket.Database.Entities.Models;
using PolyBucket.Database.Entities.Users;
using Shouldly;
using Xunit;

namespace PolyBucket.Api.Tests.Features.Users.MarkEmailVerified;

[Collection("TestCollection")]
public class MarkEmailVerifiedIntegrationTests : BaseIntegrationTest
{
    public MarkEmailVerifiedIntegrationTests(TestCollectionFixture testFixture) : base(testFixture)
    {
    }

    [Fact(DisplayName = "When mark verified has no token, the API returns 401.")]
    public async Task MarkEmailVerified_NoToken_ReturnsUnauthorized()
    {
        // Arrange
        await ResetStateAsync();
        var target = await CreateTestUser("verify-auth-target@test.com");
        var client = Factory.CreateClient();

        // Act
        var response = await client.PostAsync($"/api/admin/users/{target.Id}/verify-email", null);

        // Assert
        response.StatusCode.ShouldBe(HttpStatusCode.Unauthorized);
    }

    [Fact(DisplayName = "When the caller cannot manage users, mark verified returns 403.")]
    public async Task MarkEmailVerified_MissingPermission_ReturnsForbidden()
    {
        // Arrange
        await ResetStateAsync();
        var caller = await CreateTestUser("verify-plain@test.com");
        var target = await CreateTestUser("verify-plain-target@test.com");
        var client = await ClientFor(caller.Email);

        // Act
        var response = await client.PostAsync($"/api/admin/users/{target.Id}/verify-email", null);

        // Assert
        response.StatusCode.ShouldBe(HttpStatusCode.Forbidden);
    }

    [Fact(DisplayName = "When manage-users is granted on an extra role, mark verified succeeds.")]
    public async Task MarkEmailVerified_ExtraRole_AllowsVerify()
    {
        // Arrange
        await ResetStateAsync();
        var caller = await CreateTestUser("verify-extra@test.com");
        var target = await CreateTestUser("verify-extra-target@test.com");
        target.EmailVerifiedAt = null;
        await DbContext.SaveChangesAsync();
        var bare = await AclIntegrationUsers.AddRole(DbContext, "BareVerify", 18);
        await AclIntegrationUsers.SetPrimaryRole(DbContext, caller.Id, bare.Id);
        var denied = await ClientFor(caller.Email);
        (await denied.PostAsync($"/api/admin/users/{target.Id}/verify-email", null)).StatusCode.ShouldBe(HttpStatusCode.Forbidden);
        await AclIntegrationUsers.Grant(DbContext, bare.Id, PermissionConstants.ADMIN_MANAGE_USERS);
        var allowed = await ClientFor(caller.Email);

        // Act
        var response = await allowed.PostAsync($"/api/admin/users/{target.Id}/verify-email", null);

        // Assert
        response.StatusCode.ShouldBe(HttpStatusCode.OK);
    }

    [Fact(DisplayName = "When the verify target does not exist, the API returns 404.")]
    public async Task MarkEmailVerified_UnknownUser_ReturnsNotFound()
    {
        // Arrange
        await ResetStateAsync();
        var admin = await CreateManager("verify-missing@test.com");
        var client = await ClientFor(admin.Email);

        // Act
        var response = await client.PostAsync($"/api/admin/users/{Guid.NewGuid()}/verify-email", null);

        // Assert
        response.StatusCode.ShouldBe(HttpStatusCode.NotFound);
    }

    [Fact(DisplayName = "When an admin verifies an email, one audit row is written and a second call adds none.")]
    public async Task MarkEmailVerified_SecondCall_DoesNotAddAudit()
    {
        // Arrange
        await ResetStateAsync();
        var admin = await CreateManager("verify-ok@test.com");
        var target = await CreateTestUser("verify-ok-target@test.com");
        target.EmailVerifiedAt = null;
        await DbContext.SaveChangesAsync();
        var client = await ClientFor(admin.Email);

        // Act
        var first = await client.PostAsync($"/api/admin/users/{target.Id}/verify-email", null);
        var second = await client.PostAsync($"/api/admin/users/{target.Id}/verify-email", null);

        // Assert
        first.StatusCode.ShouldBe(HttpStatusCode.OK);
        second.StatusCode.ShouldBe(HttpStatusCode.OK);
        DbContext.ChangeTracker.Clear();
        var stored = await DbContext.Users.AsNoTracking().SingleAsync(user => user.Id == target.Id);
        stored.EmailVerifiedAt.ShouldNotBeNull();
        var audits = await DbContext.UserAuditLogs.AsNoTracking()
            .CountAsync(log => log.UserId == target.Id && log.Action == UserAuditAction.EmailMarkedVerified);
        audits.ShouldBe(1);
    }

    private async Task<User> CreateManager(string email)
    {
        var admin = await CreateTestUser(email);
        var role = await AclIntegrationUsers.RequireRole(DbContext, "Admin");
        await AclIntegrationUsers.SetPrimaryRole(DbContext, admin.Id, role.Id);
        await AclIntegrationUsers.Grant(DbContext, role.Id, PermissionConstants.ADMIN_MANAGE_USERS);
        return admin;
    }

    private async Task<HttpClient> ClientFor(string email)
    {
        var client = Factory.CreateClient();
        var token = await GetAuthTokenWithClient(client, email, "TestPassword123!");
        AuthHostSupport.SetBearer(client, token);
        return client;
    }
}
