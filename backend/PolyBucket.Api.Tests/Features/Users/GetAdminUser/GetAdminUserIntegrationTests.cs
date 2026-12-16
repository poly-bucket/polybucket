using System.Net;
using System.Text.Json;
using Microsoft.EntityFrameworkCore;
using PolyBucket.Api.Features.ACL.Domain;
using PolyBucket.Api.Tests.Features.ACL;
using PolyBucket.Api.Tests.Features.Authentication;
using PolyBucket.Database.Entities.Models;
using Shouldly;
using Xunit;

namespace PolyBucket.Api.Tests.Features.Users.GetAdminUser;

[Collection("TestCollection")]
public class GetAdminUserIntegrationTests : BaseIntegrationTest
{
    public GetAdminUserIntegrationTests(TestCollectionFixture testFixture) : base(testFixture)
    {
    }

    [Fact(DisplayName = "When the admin user request has no token, the API returns 401.")]
    public async Task GetAdminUser_NoToken_ReturnsUnauthorized()
    {
        // Arrange
        await ResetStateAsync();
        var target = await CreateTestUser("admin-user-auth@test.com");
        var client = Factory.CreateClient();

        // Act
        var response = await client.GetAsync($"/api/admin/users/{target.Id}");

        // Assert
        response.StatusCode.ShouldBe(HttpStatusCode.Unauthorized);
    }

    [Fact(DisplayName = "When the caller cannot manage users, the admin user request returns 403.")]
    public async Task GetAdminUser_MissingPermission_ReturnsForbidden()
    {
        // Arrange
        await ResetStateAsync();
        var caller = await CreateTestUser("admin-user-plain@test.com");
        var client = await ClientFor(caller.Email);

        // Act
        var response = await client.GetAsync($"/api/admin/users/{caller.Id}");

        // Assert
        response.StatusCode.ShouldBe(HttpStatusCode.Forbidden);
    }

    [Fact(DisplayName = "When the admin user does not exist, the API returns 404.")]
    public async Task GetAdminUser_UnknownUser_ReturnsNotFound()
    {
        // Arrange
        await ResetStateAsync();
        var admin = await CreateManager("admin-user-missing@test.com");
        var client = await ClientFor(admin.Email);

        // Act
        var response = await client.GetAsync($"/api/admin/users/{Guid.NewGuid()}");

        // Assert
        response.StatusCode.ShouldBe(HttpStatusCode.NotFound);
    }

    [Fact(DisplayName = "When the admin user exists, the response has no password hash.")]
    public async Task GetAdminUser_Exists_OmitsPasswordHash()
    {
        // Arrange
        await ResetStateAsync();
        var admin = await CreateManager("admin-user-ok@test.com");
        var target = await CreateTestUser("admin-user-target@test.com");
        var client = await ClientFor(admin.Email);

        // Act
        var response = await client.GetAsync($"/api/admin/users/{target.Id}");

        // Assert
        response.StatusCode.ShouldBe(HttpStatusCode.OK);
        var body = await response.Content.ReadAsStringAsync();
        using var document = JsonDocument.Parse(body);
        document.RootElement.GetProperty("email").GetString().ShouldBe(target.Email);
        document.RootElement.TryGetProperty("passwordHash", out _).ShouldBeFalse();
        body.ShouldNotContain(target.PasswordHash);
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
