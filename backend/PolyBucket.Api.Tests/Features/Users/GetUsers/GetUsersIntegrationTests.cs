using System.Net;
using System.Text.Json;
using PolyBucket.Api.Features.ACL.Domain;
using PolyBucket.Api.Features.Users.GetUsers.Domain;
using PolyBucket.Api.Tests.Features.ACL;
using PolyBucket.Api.Tests.Features.Authentication;
using PolyBucket.Database.Entities.Models;
using Shouldly;
using Xunit;

namespace PolyBucket.Api.Tests.Features.Users.GetUsers;

[Collection("TestCollection")]
public class GetUsersIntegrationTests : BaseIntegrationTest
{
    public GetUsersIntegrationTests(TestCollectionFixture testFixture) : base(testFixture)
    {
    }

    [Fact(DisplayName = "When the user list has no token, the API returns 401.")]
    public async Task GetUsers_NoToken_ReturnsUnauthorized()
    {
        // Arrange
        await ResetStateAsync();
        var client = Factory.CreateClient();

        // Act
        var response = await client.GetAsync("/api/admin/users");

        // Assert
        response.StatusCode.ShouldBe(HttpStatusCode.Unauthorized);
    }

    [Fact(DisplayName = "When the caller cannot manage users, the user list returns 403.")]
    public async Task GetUsers_MissingPermission_ReturnsForbidden()
    {
        // Arrange
        await ResetStateAsync();
        var caller = await CreateTestUser("users-plain@test.com");
        var client = await ClientFor(caller.Email);

        // Act
        var response = await client.GetAsync("/api/admin/users");

        // Assert
        response.StatusCode.ShouldBe(HttpStatusCode.Forbidden);
    }

    [Fact(DisplayName = "When manage-users is granted on an extra role, the user list succeeds.")]
    public async Task GetUsers_ExtraRole_AllowsList()
    {
        // Arrange
        await ResetStateAsync();
        var caller = await CreateTestUser("users-extra@test.com");
        var bare = await AclIntegrationUsers.AddRole(DbContext, "BareList", 17);
        await AclIntegrationUsers.SetPrimaryRole(DbContext, caller.Id, bare.Id);
        var denied = await ClientFor(caller.Email);
        (await denied.GetAsync("/api/admin/users")).StatusCode.ShouldBe(HttpStatusCode.Forbidden);
        await AclIntegrationUsers.Grant(DbContext, bare.Id, PermissionConstants.ADMIN_MANAGE_USERS);
        var allowed = await ClientFor(caller.Email);

        // Act
        var response = await allowed.GetAsync("/api/admin/users");

        // Assert
        response.StatusCode.ShouldBe(HttpStatusCode.OK);
    }

    [Fact(DisplayName = "When the page is invalid, the user list returns 400.")]
    public async Task GetUsers_InvalidPage_ReturnsBadRequest()
    {
        // Arrange
        await ResetStateAsync();
        var admin = await CreateManager("users-page@test.com");
        var client = await ClientFor(admin.Email);

        // Act
        var response = await client.GetAsync("/api/admin/users?page=0");

        // Assert
        response.StatusCode.ShouldBe(HttpStatusCode.BadRequest);
    }

    [Fact(DisplayName = "When the page size is invalid, the user list returns 400.")]
    public async Task GetUsers_InvalidPageSize_ReturnsBadRequest()
    {
        // Arrange
        await ResetStateAsync();
        var admin = await CreateManager("users-size@test.com");
        var client = await ClientFor(admin.Email);

        // Act
        var response = await client.GetAsync("/api/admin/users?pageSize=101");

        // Assert
        response.StatusCode.ShouldBe(HttpStatusCode.BadRequest);
    }

    [Fact(DisplayName = "When the sort field is invalid, the user list returns 400.")]
    public async Task GetUsers_InvalidSort_ReturnsBadRequest()
    {
        // Arrange
        await ResetStateAsync();
        var admin = await CreateManager("users-sort@test.com");
        var client = await ClientFor(admin.Email);

        // Act
        var response = await client.GetAsync("/api/admin/users?sortBy=nope");

        // Assert
        response.StatusCode.ShouldBe(HttpStatusCode.BadRequest);
        (await response.Content.ReadAsStringAsync()).ShouldContain("Invalid sort field");
    }

    [Fact(DisplayName = "When the search matches a username, the user list returns that user.")]
    public async Task GetUsers_Search_ReturnsMatch()
    {
        // Arrange
        await ResetStateAsync();
        var admin = await CreateManager("users-search-admin@test.com");
        var target = await CreateTestUser("users-search-target@test.com");
        var client = await ClientFor(admin.Email);

        // Act
        var response = await client.GetAsync($"/api/admin/users?searchQuery={target.Username}");

        // Assert
        var page = await Read(response);
        page.Users.ShouldContain(user => user.Id == target.Id);
    }

    [Fact(DisplayName = "When the role filter is User, the user list returns users in that role.")]
    public async Task GetUsers_RoleFilter_ReturnsRole()
    {
        // Arrange
        await ResetStateAsync();
        var admin = await CreateManager("users-role-admin@test.com");
        var target = await CreateTestUser("users-role-target@test.com");
        var client = await ClientFor(admin.Email);

        // Act
        var response = await client.GetAsync("/api/admin/users?roleFilter=User");

        // Assert
        var page = await Read(response);
        page.Users.ShouldContain(user => user.Id == target.Id);
        page.Users.ShouldNotContain(user => user.Id == admin.Id);
    }

    [Fact(DisplayName = "When the status filter is Banned, the user list returns banned users.")]
    public async Task GetUsers_BannedStatus_ReturnsBannedUser()
    {
        // Arrange
        await ResetStateAsync();
        var admin = await CreateManager("users-ban-admin@test.com");
        var banned = await CreateTestUser("users-ban-target@test.com");
        banned.IsBanned = true;
        await DbContext.SaveChangesAsync();
        var client = await ClientFor(admin.Email);

        // Act
        var response = await client.GetAsync("/api/admin/users?statusFilter=Banned");

        // Assert
        var page = await Read(response);
        page.Users.ShouldContain(user => user.Id == banned.Id);
        page.Users.ShouldNotContain(user => user.Id == admin.Id);
    }

    [Fact(DisplayName = "When the search matches nobody, the user list is empty.")]
    public async Task GetUsers_EmptySearch_ReturnsEmptyList()
    {
        // Arrange
        await ResetStateAsync();
        var admin = await CreateManager("users-empty@test.com");
        var client = await ClientFor(admin.Email);

        // Act
        var response = await client.GetAsync("/api/admin/users?searchQuery=zzzz-no-such-user");

        // Assert
        var page = await Read(response);
        page.Users.ShouldBeEmpty();
        page.TotalCount.ShouldBe(0);
    }

    [Fact(DisplayName = "When the user list is returned, the JSON has no password hash.")]
    public async Task GetUsers_Response_OmitsPasswordHash()
    {
        // Arrange
        await ResetStateAsync();
        var admin = await CreateManager("users-hash@test.com");
        var client = await ClientFor(admin.Email);

        // Act
        var response = await client.GetAsync("/api/admin/users");

        // Assert
        response.StatusCode.ShouldBe(HttpStatusCode.OK);
        var body = await response.Content.ReadAsStringAsync();
        body.ShouldNotContain("passwordHash");
        body.ShouldNotContain(admin.PasswordHash);
    }

    private static async Task<GetUsersResult> Read(HttpResponseMessage response)
    {
        response.StatusCode.ShouldBe(HttpStatusCode.OK);
        var page = JsonSerializer.Deserialize<GetUsersResult>(
            await response.Content.ReadAsStringAsync(),
            new JsonSerializerOptions { PropertyNameCaseInsensitive = true });
        page.ShouldNotBeNull();
        return page!;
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
