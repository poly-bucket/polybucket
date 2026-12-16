using System.Net;
using Microsoft.EntityFrameworkCore;
using PolyBucket.Api.Features.ACL.Domain;
using PolyBucket.Api.Tests.Features.ACL;
using PolyBucket.Api.Tests.Features.Authentication;
using PolyBucket.Database.Entities.Models;
using Shouldly;
using Xunit;

namespace PolyBucket.Api.Tests.Features.Users.UnbanUser;

[Collection("TestCollection")]
public class UnbanUserIntegrationTests : BaseIntegrationTest
{
    public UnbanUserIntegrationTests(TestCollectionFixture testFixture) : base(testFixture)
    {
    }

    [Fact(DisplayName = "When the unban request has no token, the API returns 401.")]
    public async Task Unban_NoToken_ReturnsUnauthorized()
    {
        // Arrange
        await ResetStateAsync();
        var target = await CreateTestUser("unban-auth-target@test.com");
        var client = Factory.CreateClient();

        // Act
        var response = await client.PostAsync($"/api/admin/users/{target.Id}/unban", null);

        // Assert
        response.StatusCode.ShouldBe(HttpStatusCode.Unauthorized);
    }

    [Fact(DisplayName = "When the caller lacks ban permission, unban returns 403.")]
    public async Task Unban_MissingPermission_ReturnsForbidden()
    {
        // Arrange
        await ResetStateAsync();
        var caller = await CreateTestUser("unban-user@test.com");
        var target = await CreateTestUser("unban-forbidden-target@test.com");
        var client = await ClientFor(caller.Email);

        // Act
        var response = await client.PostAsync($"/api/admin/users/{target.Id}/unban", null);

        // Assert
        response.StatusCode.ShouldBe(HttpStatusCode.Forbidden);
    }

    [Fact(DisplayName = "When the unban target does not exist, the API returns 404.")]
    public async Task Unban_UnknownUser_ReturnsNotFound()
    {
        // Arrange
        await ResetStateAsync();
        var admin = await CreateBanner("unban-missing@test.com");
        var client = await ClientFor(admin.Email);

        // Act
        var response = await client.PostAsync($"/api/admin/users/{Guid.NewGuid()}/unban", null);

        // Assert
        response.StatusCode.ShouldBe(HttpStatusCode.NotFound);
    }

    [Fact(DisplayName = "When the user is not banned, unban returns 400.")]
    public async Task Unban_NotBanned_ReturnsBadRequest()
    {
        // Arrange
        await ResetStateAsync();
        var admin = await CreateBanner("unban-clear@test.com");
        var target = await CreateTestUser("unban-clear-target@test.com");
        var client = await ClientFor(admin.Email);

        // Act
        var response = await client.PostAsync($"/api/admin/users/{target.Id}/unban", null);

        // Assert
        response.StatusCode.ShouldBe(HttpStatusCode.BadRequest);
        (await response.Content.ReadAsStringAsync()).ShouldContain("not banned");
    }

    [Fact(DisplayName = "When unban succeeds, the ban fields are cleared.")]
    public async Task Unban_Valid_ClearsBanFields()
    {
        // Arrange
        await ResetStateAsync();
        var admin = await CreateBanner("unban-ok@test.com");
        var target = await CreateTestUser("unban-ok-target@test.com");
        target.IsBanned = true;
        target.BannedAt = DateTime.UtcNow;
        target.BannedByUserId = admin.Id;
        target.BanReason = "spam";
        target.BanExpiresAt = DateTime.UtcNow.AddDays(1);
        await DbContext.SaveChangesAsync();
        var client = await ClientFor(admin.Email);

        // Act
        var response = await client.PostAsync($"/api/admin/users/{target.Id}/unban", null);

        // Assert
        response.StatusCode.ShouldBe(HttpStatusCode.OK);
        DbContext.ChangeTracker.Clear();
        var stored = await DbContext.Users.AsNoTracking().SingleAsync(user => user.Id == target.Id);
        stored.IsBanned.ShouldBeFalse();
        stored.BannedAt.ShouldBeNull();
        stored.BannedByUserId.ShouldBeNull();
        stored.BanReason.ShouldBeNull();
        stored.BanExpiresAt.ShouldBeNull();
    }

    private async Task<User> CreateBanner(string email)
    {
        var admin = await CreateTestUser(email);
        var adminRole = await AclIntegrationUsers.RequireRole(DbContext, "Admin");
        await AclIntegrationUsers.SetPrimaryRole(DbContext, admin.Id, adminRole.Id);
        await AclIntegrationUsers.Grant(DbContext, adminRole.Id, PermissionConstants.ADMIN_BAN_USERS);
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
