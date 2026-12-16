using System.Net;
using System.Text.Json;
using Microsoft.EntityFrameworkCore;
using PolyBucket.Api.Features.ACL.Domain;
using PolyBucket.Api.Features.Authentication.Services;
using PolyBucket.Api.Tests.Features.ACL;
using PolyBucket.Api.Tests.Features.Authentication;
using PolyBucket.Database.Entities.Models;
using Shouldly;
using Xunit;

namespace PolyBucket.Api.Tests.Features.Users.GeneratePasswordResetLink;

[Collection("TestCollection")]
public class GeneratePasswordResetLinkIntegrationTests : BaseIntegrationTest
{
    public GeneratePasswordResetLinkIntegrationTests(TestCollectionFixture testFixture) : base(testFixture)
    {
    }

    [Fact(DisplayName = "When the reset link request has no token, the API returns 401.")]
    public async Task Generate_NoToken_ReturnsUnauthorized()
    {
        // Arrange
        await ResetStateAsync();
        var target = await CreateTestUser("reset-auth-target@test.com");
        var client = Factory.CreateClient();

        // Act
        var response = await client.PostAsync($"/api/admin/users/{target.Id}/password-reset-link", null);

        // Assert
        response.StatusCode.ShouldBe(HttpStatusCode.Unauthorized);
    }

    [Fact(DisplayName = "When the caller cannot manage users, the reset link returns 403.")]
    public async Task Generate_MissingPermission_ReturnsForbidden()
    {
        // Arrange
        await ResetStateAsync();
        var caller = await CreateTestUser("reset-plain@test.com");
        var target = await CreateTestUser("reset-plain-target@test.com");
        var client = await ClientFor(caller.Email);

        // Act
        var response = await client.PostAsync($"/api/admin/users/{target.Id}/password-reset-link", null);

        // Assert
        response.StatusCode.ShouldBe(HttpStatusCode.Forbidden);
    }

    [Fact(DisplayName = "When manage-users is granted on an extra role, the reset link succeeds.")]
    public async Task Generate_ExtraRole_AllowsLink()
    {
        // Arrange
        await ResetStateAsync();
        var caller = await CreateTestUser("reset-extra@test.com");
        var target = await CreateTestUser("reset-extra-target@test.com");
        var bare = await AclIntegrationUsers.AddRole(DbContext, "BareReset", 16);
        await AclIntegrationUsers.SetPrimaryRole(DbContext, caller.Id, bare.Id);
        var denied = await ClientFor(caller.Email);
        (await denied.PostAsync($"/api/admin/users/{target.Id}/password-reset-link", null)).StatusCode.ShouldBe(HttpStatusCode.Forbidden);
        await AclIntegrationUsers.Grant(DbContext, bare.Id, PermissionConstants.ADMIN_MANAGE_USERS);
        var allowed = await ClientFor(caller.Email);

        // Act
        var response = await allowed.PostAsync($"/api/admin/users/{target.Id}/password-reset-link", null);

        // Assert
        response.StatusCode.ShouldBe(HttpStatusCode.OK);
    }

    [Fact(DisplayName = "When the reset target does not exist, the body has no token.")]
    public async Task Generate_UnknownUser_ReturnsNotFoundWithoutToken()
    {
        // Arrange
        await ResetStateAsync();
        var admin = await CreateManager("reset-missing@test.com");
        var client = await ClientFor(admin.Email);

        // Act
        var response = await client.PostAsync($"/api/admin/users/{Guid.NewGuid()}/password-reset-link", null);

        // Assert
        response.StatusCode.ShouldBe(HttpStatusCode.NotFound);
        var body = await response.Content.ReadAsStringAsync();
        body.ShouldContain("User not found");
        body.ShouldNotContain("token=");
    }

    [Fact(DisplayName = "When a reset link is created, the response is no-store and the database stores only the hash.")]
    public async Task Generate_Success_StoresHashAndNoStore()
    {
        // Arrange
        await ResetStateAsync();
        var admin = await CreateManager("reset-ok@test.com");
        var target = await CreateTestUser("reset-ok-target@test.com");
        var client = await ClientFor(admin.Email);

        // Act
        var response = await client.PostAsync($"/api/admin/users/{target.Id}/password-reset-link", null);

        // Assert
        response.StatusCode.ShouldBe(HttpStatusCode.OK);
        response.Headers.CacheControl.ShouldNotBeNull();
        response.Headers.CacheControl!.NoStore.ShouldBeTrue();
        var raw = await RawToken(response);
        DbContext.ChangeTracker.Clear();
        var stored = await DbContext.PasswordResetTokens.AsNoTracking().SingleAsync(token => token.Email == target.Email);
        stored.Token.ShouldBe(TokenHasher.Hash(raw));
        stored.Token.ShouldNotBe(raw);
    }

    [Fact(DisplayName = "When a second reset link is created, the stored hash changes.")]
    public async Task Generate_SecondCall_StoresNewHash()
    {
        // Arrange
        await ResetStateAsync();
        var admin = await CreateManager("reset-twice@test.com");
        var target = await CreateTestUser("reset-twice-target@test.com");
        var client = await ClientFor(admin.Email);
        var first = await client.PostAsync($"/api/admin/users/{target.Id}/password-reset-link", null);
        var firstRaw = await RawToken(first);

        // Act
        var second = await client.PostAsync($"/api/admin/users/{target.Id}/password-reset-link", null);

        // Assert
        second.StatusCode.ShouldBe(HttpStatusCode.OK);
        var secondRaw = await RawToken(second);
        secondRaw.ShouldNotBe(firstRaw);
        DbContext.ChangeTracker.Clear();
        var hashes = await DbContext.PasswordResetTokens.AsNoTracking()
            .Where(token => token.Email == target.Email)
            .Select(token => token.Token)
            .ToListAsync();
        hashes.Count.ShouldBe(2);
        hashes.ShouldContain(TokenHasher.Hash(firstRaw));
        hashes.ShouldContain(TokenHasher.Hash(secondRaw));
        hashes.Distinct().Count().ShouldBe(2);
    }

    private static async Task<string> RawToken(HttpResponseMessage response)
    {
        using var document = JsonDocument.Parse(await response.Content.ReadAsStringAsync());
        var path = document.RootElement.GetProperty("path").GetString();
        path.ShouldNotBeNull();
        var raw = Uri.UnescapeDataString(path!.Split("token=", StringSplitOptions.None)[1]);
        raw.ShouldNotBeNullOrWhiteSpace();
        return raw;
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
