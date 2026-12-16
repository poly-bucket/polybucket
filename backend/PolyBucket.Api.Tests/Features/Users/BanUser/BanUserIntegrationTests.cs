using System;
using System.Net;
using System.Net.Http.Json;
using System.Threading;
using System.Threading.Tasks;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using PolyBucket.Api.Features.ACL.Domain;
using PolyBucket.Api.Features.Users.BanUser.Domain;
using PolyBucket.Api.Features.Users.GetBannedUsers.Domain;
using PolyBucket.Api.Tests.Features.ACL;
using PolyBucket.Api.Tests.Features.Authentication;
using PolyBucket.Database.Entities.Models;
using Shouldly;
using Xunit;

namespace PolyBucket.Api.Tests.Features.Users.BanUser;

[Collection("TestCollection")]
public class BanUserIntegrationTests : BaseIntegrationTest
{
    public BanUserIntegrationTests(TestCollectionFixture testFixture) : base(testFixture)
    {
    }

    [Fact(DisplayName = "When an admin bans a user, BannedByUserId is stored and appears in banned users list.")]
    public async Task BanUser_PersistsBannedByUserId()
    {
        // Arrange
        await ResetStateAsync();
        var moderator = await UserFactory.CreateTestUser();
        var target = await UserFactory.CreateTestUser();
        var banService = ServiceScope.ServiceProvider.GetRequiredService<IBanUserService>();
        var listService = ServiceScope.ServiceProvider.GetRequiredService<IGetBannedUsersService>();

        // Act
        await banService.BanUserAsync(target.Id, moderator.Id, "policy", null, CancellationToken.None);

        // Assert
        var reloaded = await DbContext.Users.AsNoTracking().SingleAsync(u => u.Id == target.Id);
        reloaded.IsBanned.ShouldBeTrue();
        reloaded.BannedByUserId.ShouldBe(moderator.Id);

        var list = await listService.GetBannedUsersAsync(1, 50, CancellationToken.None);
        list.Users.ShouldContain(u => u.Id == target.Id && u.BannedByUsername == moderator.Username);
    }

    [Fact(DisplayName = "When the ban request has no token, the API returns 401.")]
    public async Task BanUser_NoToken_ReturnsUnauthorized()
    {
        // Arrange
        await ResetStateAsync();
        var target = await CreateTestUser("ban-http-target@test.com");
        var client = Factory.CreateClient();

        // Act
        var response = await client.PostAsJsonAsync($"/api/admin/users/{target.Id}/ban", new { reason = "spam account" });

        // Assert
        response.StatusCode.ShouldBe(HttpStatusCode.Unauthorized);
    }

    [Fact(DisplayName = "When the caller can manage users but cannot ban them, the API returns 403.")]
    public async Task BanUser_ManageUsersWithoutBan_ReturnsForbidden()
    {
        // Arrange
        await ResetStateAsync();
        var caller = await CreateTestUser("ban-http-manager@test.com");
        var target = await CreateTestUser("ban-http-victim@test.com");
        var role = await AclIntegrationUsers.AddRole(DbContext, "UserManagers", 40);
        await AclIntegrationUsers.Grant(DbContext, role.Id, PermissionConstants.ADMIN_MANAGE_USERS);
        await AclIntegrationUsers.SetPrimaryRole(DbContext, caller.Id, role.Id);
        var client = await ClientFor(caller.Email);

        // Act
        var response = await client.PostAsJsonAsync($"/api/admin/users/{target.Id}/ban", new { reason = "spam account" });

        // Assert
        response.StatusCode.ShouldBe(HttpStatusCode.Forbidden);
    }

    [Fact(DisplayName = "When the ban reason is shorter than 3 characters, the API returns 400.")]
    public async Task BanUser_ShortReason_ReturnsBadRequest()
    {
        // Arrange
        await ResetStateAsync();
        var admin = await CreateBanner("ban-http-short@test.com");
        var target = await CreateTestUser("ban-http-short-target@test.com");
        var client = await ClientFor(admin.Email);

        // Act
        var response = await client.PostAsJsonAsync($"/api/admin/users/{target.Id}/ban", new { reason = "no" });

        // Assert
        response.StatusCode.ShouldBe(HttpStatusCode.BadRequest);
    }

    [Fact(DisplayName = "When the ban target does not exist, the API returns 404.")]
    public async Task BanUser_UnknownUser_ReturnsNotFound()
    {
        // Arrange
        await ResetStateAsync();
        var admin = await CreateBanner("ban-http-missing@test.com");
        var client = await ClientFor(admin.Email);

        // Act
        var response = await client.PostAsJsonAsync($"/api/admin/users/{Guid.NewGuid()}/ban", new { reason = "spam account" });

        // Assert
        response.StatusCode.ShouldBe(HttpStatusCode.NotFound);
    }

    [Fact(DisplayName = "When the user is already banned, the API returns 400.")]
    public async Task BanUser_AlreadyBanned_ReturnsBadRequest()
    {
        // Arrange
        await ResetStateAsync();
        var admin = await CreateBanner("ban-http-again@test.com");
        var target = await CreateTestUser("ban-http-again-target@test.com");
        var client = await ClientFor(admin.Email);
        var first = await client.PostAsJsonAsync($"/api/admin/users/{target.Id}/ban", new { reason = "spam account" });
        first.StatusCode.ShouldBe(HttpStatusCode.OK);

        // Act
        var second = await client.PostAsJsonAsync($"/api/admin/users/{target.Id}/ban", new { reason = "spam account" });

        // Assert
        second.StatusCode.ShouldBe(HttpStatusCode.BadRequest);
        (await second.Content.ReadAsStringAsync()).ShouldContain("already banned");
    }

    [Fact(DisplayName = "When the caller bans themselves, the API returns 400.")]
    public async Task BanUser_Self_ReturnsBadRequest()
    {
        // Arrange
        await ResetStateAsync();
        var admin = await CreateBanner("ban-http-self@test.com");
        var client = await ClientFor(admin.Email);

        // Act
        var response = await client.PostAsJsonAsync($"/api/admin/users/{admin.Id}/ban", new { reason = "spam account" });

        // Assert
        response.StatusCode.ShouldBe(HttpStatusCode.BadRequest);
        (await response.Content.ReadAsStringAsync()).ShouldContain("Cannot ban yourself");
    }

    [Fact(DisplayName = "When a ban is valid, the API stores the actor, reason, and expiry.")]
    public async Task BanUser_Valid_PersistsBan()
    {
        // Arrange
        await ResetStateAsync();
        var admin = await CreateBanner("ban-http-ok@test.com");
        var target = await CreateTestUser("ban-http-ok-target@test.com");
        var expiresAt = new DateTime(2026, 12, 1, 0, 0, 0, DateTimeKind.Utc);
        var client = await ClientFor(admin.Email);

        // Act
        var response = await client.PostAsJsonAsync($"/api/admin/users/{target.Id}/ban", new
        {
            reason = "spam account",
            expiresAt
        });

        // Assert
        response.StatusCode.ShouldBe(HttpStatusCode.OK);
        DbContext.ChangeTracker.Clear();
        var stored = await DbContext.Users.AsNoTracking().SingleAsync(user => user.Id == target.Id);
        stored.IsBanned.ShouldBeTrue();
        stored.BannedByUserId.ShouldBe(admin.Id);
        stored.BanReason.ShouldBe("spam account");
        stored.BanExpiresAt.ShouldBe(expiresAt);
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
