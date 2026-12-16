using System.Net;
using System.Text.Json;
using PolyBucket.Database.Entities.Models;
using Microsoft.EntityFrameworkCore;
using PolyBucket.Api.Features.ACL.Domain;
using PolyBucket.Api.Features.Users.GetBannedUsers.Http;
using PolyBucket.Api.Middleware;
using PolyBucket.Api.Tests.Features.ACL;
using PolyBucket.Api.Tests.Features.Authentication;
using Shouldly;
using Xunit;

namespace PolyBucket.Api.Tests.Features.Users.GetBannedUsers;

[Collection("TestCollection")]
public class GetBannedUsersIntegrationTests : BaseIntegrationTest
{
    public GetBannedUsersIntegrationTests(TestCollectionFixture testFixture) : base(testFixture)
    {
    }

    [Fact(DisplayName = "When the banned list has no token, the API returns 401.")]
    public async Task GetBannedUsers_NoToken_ReturnsUnauthorized()
    {
        // Arrange
        await ResetStateAsync();
        var client = Factory.CreateClient();

        // Act
        var response = await client.GetAsync("/api/admin/users/banned");

        // Assert
        response.StatusCode.ShouldBe(HttpStatusCode.Unauthorized);
    }

    [Fact(DisplayName = "When the caller lacks ban permission, the banned list returns 403.")]
    public async Task GetBannedUsers_MissingPermission_ReturnsForbidden()
    {
        // Arrange
        await ResetStateAsync();
        var caller = await CreateTestUser("banned-list-user@test.com");
        var client = await ClientFor(caller.Email);

        // Act
        var response = await client.GetAsync("/api/admin/users/banned");

        // Assert
        response.StatusCode.ShouldBe(HttpStatusCode.Forbidden);
    }

    [Fact(DisplayName = "When the caller can ban users, the list contains banned users and omits active users.")]
    public async Task GetBannedUsers_WithPermission_ReturnsBannedUserOnly()
    {
        // Arrange
        await ResetStateAsync();
        var admin = await CreateAdmin("banned-list-admin@test.com");
        var banned = await CreateTestUser("banned-list-target@test.com");
        var active = await CreateTestUser("banned-list-active@test.com");
        banned.IsBanned = true;
        banned.BannedAt = DateTime.UtcNow;
        banned.BanReason = "spam";
        await DbContext.SaveChangesAsync();
        var client = await ClientFor(admin.Email);

        // Act
        var response = await client.GetAsync("/api/admin/users/banned");

        // Assert
        response.StatusCode.ShouldBe(HttpStatusCode.OK);
        var page = JsonSerializer.Deserialize<BannedUsersListResponse>(
            await response.Content.ReadAsStringAsync(),
            new JsonSerializerOptions { PropertyNameCaseInsensitive = true });
        page.ShouldNotBeNull();
        page!.Users.ShouldContain(user => user.Id == banned.Id);
        page.Users.ShouldNotContain(user => user.Id == active.Id);
    }

    [Fact(DisplayName = "When the banned list page size is 101, the API returns 400.")]
    public async Task GetBannedUsers_PageSizeTooLarge_ReturnsBadRequest()
    {
        // Arrange
        await ResetStateAsync();
        var admin = await CreateAdmin("banned-list-page@test.com");
        var client = await ClientFor(admin.Email);

        // Act
        var response = await client.GetAsync("/api/admin/users/banned?page=1&pageSize=101");

        // Assert
        response.StatusCode.ShouldBe(HttpStatusCode.BadRequest);
        (await response.Content.ReadAsStringAsync()).ShouldContain("Invalid pagination parameters");
    }

    [Fact(DisplayName = "When the site is private, an anonymous admin user list returns 401 with the site access marker.")]
    public async Task GetBannedUsers_PrivateSiteAnonymous_ReturnsUnauthorized()
    {
        // Arrange
        await ResetStateAsync();
        await AuthHostSupport.SetPublicBrowsingAsync(DbContext, ServiceScope.ServiceProvider, false);
        var client = Factory.CreateClient();

        // Act
        var response = await client.GetAsync("/api/admin/users/banned");

        // Assert
        response.StatusCode.ShouldBe(HttpStatusCode.Unauthorized);
        response.Headers.GetValues(PrivateSiteAccessMiddleware.MarkerHeader).Single()
            .ShouldBe(PrivateSiteAccessMiddleware.MarkerValue);
    }

    private async Task<User> CreateAdmin(string email)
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
