using System.Net;
using System.Net.Http.Json;
using System.Text.Json;
using System.Text.RegularExpressions;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using PolyBucket.Api.Features.ACL.Domain;
using PolyBucket.Api.Features.Authentication.Services;
using PolyBucket.Api.Tests.Features.ACL;
using PolyBucket.Api.Tests.Features.Authentication;
using PolyBucket.Database.Entities.Models;
using PolyBucket.Database.Entities.SystemSettings;
using PolyBucket.Email;
using Shouldly;
using Xunit;

namespace PolyBucket.Api.Tests.Features.Users.CreateUser;

[Collection("TestCollection")]
public class CreateUserIntegrationTests : BaseIntegrationTest
{
    private static readonly Regex TokenPattern = new("token=([A-Za-z0-9%_\\-]+)", RegexOptions.Compiled);

    public CreateUserIntegrationTests(TestCollectionFixture testFixture) : base(testFixture)
    {
    }

    [Fact(DisplayName = "When create user has no token, the API returns 401.")]
    public async Task CreateUser_NoToken_ReturnsUnauthorized()
    {
        // Arrange
        await ResetStateAsync();
        var role = await AclIntegrationUsers.RequireRole(DbContext, "User");
        var client = Factory.CreateClient();

        // Act
        var response = await client.PostAsJsonAsync("/api/admin/users", Body("new-user@test.com", "newuser", role.Id));

        // Assert
        response.StatusCode.ShouldBe(HttpStatusCode.Unauthorized);
    }

    [Fact(DisplayName = "When the caller cannot manage users, create user returns 403.")]
    public async Task CreateUser_MissingPermission_ReturnsForbidden()
    {
        // Arrange
        await ResetStateAsync();
        var caller = await CreateTestUser("create-plain@test.com");
        var role = await AclIntegrationUsers.RequireRole(DbContext, "User");
        var client = await ClientFor(caller.Email);

        // Act
        var response = await client.PostAsJsonAsync("/api/admin/users", Body("create-plain-new@test.com", "plainnew", role.Id));

        // Assert
        response.StatusCode.ShouldBe(HttpStatusCode.Forbidden);
    }

    [Fact(DisplayName = "When manage-users is granted on an extra role, create user succeeds.")]
    public async Task CreateUser_ExtraRole_AllowsCreate()
    {
        // Arrange
        await ResetStateAsync();
        var caller = await CreateTestUser("create-extra@test.com");
        var bare = await AclIntegrationUsers.AddRole(DbContext, "BareCreators", 15);
        await AclIntegrationUsers.SetPrimaryRole(DbContext, caller.Id, bare.Id);
        var userRole = await AclIntegrationUsers.RequireRole(DbContext, "User");
        var denied = await ClientFor(caller.Email);
        var deniedResponse = await denied.PostAsJsonAsync("/api/admin/users", Body("create-extra-new@test.com", "extranew", userRole.Id));
        deniedResponse.StatusCode.ShouldBe(HttpStatusCode.Forbidden);
        await AclIntegrationUsers.Grant(DbContext, bare.Id, PermissionConstants.ADMIN_MANAGE_USERS);
        var allowed = await ClientFor(caller.Email);

        // Act
        var response = await allowed.PostAsJsonAsync("/api/admin/users", Body("create-extra-new@test.com", "extranew", userRole.Id));

        // Assert
        response.StatusCode.ShouldBe(HttpStatusCode.Created);
    }

    [Fact(DisplayName = "When the create user body is invalid, the API returns 400.")]
    public async Task CreateUser_InvalidBody_ReturnsBadRequest()
    {
        // Arrange
        await ResetStateAsync();
        var admin = await CreateManager("create-invalid@test.com");
        var role = await AclIntegrationUsers.RequireRole(DbContext, "User");
        var client = await ClientFor(admin.Email);

        // Act
        var response = await client.PostAsJsonAsync("/api/admin/users", Body("not-an-email", "ab", role.Id));

        // Assert
        response.StatusCode.ShouldBe(HttpStatusCode.BadRequest);
    }

    [Fact(DisplayName = "When the email is already registered, create user returns 409.")]
    public async Task CreateUser_DuplicateEmail_ReturnsConflict()
    {
        // Arrange
        await ResetStateAsync();
        var admin = await CreateManager("create-dup-email@test.com");
        var existing = await CreateTestUser("create-existing@test.com");
        var role = await AclIntegrationUsers.RequireRole(DbContext, "User");
        var client = await ClientFor(admin.Email);

        // Act
        var response = await client.PostAsJsonAsync("/api/admin/users", Body(existing.Email, "anothername", role.Id));

        // Assert
        response.StatusCode.ShouldBe(HttpStatusCode.Conflict);
    }

    [Fact(DisplayName = "When the username is already taken, create user returns 409.")]
    public async Task CreateUser_DuplicateUsername_ReturnsConflict()
    {
        // Arrange
        await ResetStateAsync();
        var admin = await CreateManager("create-dup-name@test.com");
        var existing = await CreateTestUser("create-existing-name@test.com");
        var role = await AclIntegrationUsers.RequireRole(DbContext, "User");
        var client = await ClientFor(admin.Email);

        // Act
        var response = await client.PostAsJsonAsync("/api/admin/users", Body("create-other@test.com", existing.Username, role.Id));

        // Assert
        response.StatusCode.ShouldBe(HttpStatusCode.Conflict);
    }

    [Fact(DisplayName = "When email delivery is off, create user returns a generated password and stores only a hash.")]
    public async Task CreateUser_WithoutEmail_ReturnsPasswordAndStoresHash()
    {
        // Arrange
        await ResetStateAsync();
        var admin = await CreateManager("create-password@test.com");
        var role = await AclIntegrationUsers.RequireRole(DbContext, "User");
        var client = await ClientFor(admin.Email);
        const string email = "create-password-new@test.com";

        // Act
        var response = await client.PostAsJsonAsync("/api/admin/users", Body(email, "passwordnew", role.Id));

        // Assert
        response.StatusCode.ShouldBe(HttpStatusCode.Created);
        using var document = JsonDocument.Parse(await response.Content.ReadAsStringAsync());
        var generated = document.RootElement.GetProperty("generatedPassword").GetString();
        generated.ShouldNotBeNullOrWhiteSpace();
        DbContext.ChangeTracker.Clear();
        var stored = await DbContext.Users.AsNoTracking().SingleAsync(user => user.Email == email);
        stored.PasswordHash.ShouldNotBe(generated);
        stored.PasswordHash.ShouldNotContain(generated!);
        (await DbContext.PasswordResetTokens.CountAsync(token => token.Email == email)).ShouldBe(0);
    }

    [Fact(DisplayName = "When an invite email is queued, the response has no password and the database stores the token hash.")]
    public async Task CreateUser_InviteQueued_OmitsPasswordAndStoresHash()
    {
        // Arrange
        await ResetStateAsync();
        await EnableEmailAsync();
        var admin = await CreateManager("create-invite@test.com");
        var role = await AclIntegrationUsers.RequireRole(DbContext, "User");
        var client = await ClientFor(admin.Email);
        const string email = "create-invite-new@test.com";

        // Act
        var response = await client.PostAsJsonAsync("/api/admin/users", Body(email, "invitenew", role.Id));

        // Assert
        var body = await response.Content.ReadAsStringAsync();
        response.StatusCode.ShouldBe(HttpStatusCode.Created);
        using var document = JsonDocument.Parse(body);
        document.RootElement.GetProperty("generatedPassword").ValueKind.ShouldBe(JsonValueKind.Null);
        document.RootElement.GetProperty("inviteEmailQueued").GetBoolean().ShouldBeTrue();
        using var scope = Factory.Services.CreateScope();
        await scope.ServiceProvider.GetRequiredService<IEmailDispatcher>().DispatchPendingAsync();
        var message = Factory.EmailTransport.SentTo(email).Last();
        var match = TokenPattern.Match(message.TextBody);
        match.Success.ShouldBeTrue();
        var raw = Uri.UnescapeDataString(match.Groups[1].Value);
        body.ShouldNotContain(raw);
        DbContext.ChangeTracker.Clear();
        var stored = await DbContext.PasswordResetTokens.AsNoTracking().SingleAsync(token => token.Email == email);
        stored.Token.ShouldBe(TokenHasher.Hash(raw));
        stored.Token.ShouldNotBe(raw);
    }

    private static object Body(string email, string username, Guid roleId) => new
    {
        email,
        username,
        roleId,
        markEmailVerified = true
    };

    private async Task EnableEmailAsync()
    {
        DbContext.SystemSettings.AddRange(
            new SystemSetting { Key = EmailSystemSettingKeys.EmailTransport, Value = nameof(EmailTransportKind.Log) },
            new SystemSetting { Key = EmailSystemSettingKeys.EmailFromAddress, Value = "noreply@polybucket.test" },
            new SystemSetting { Key = EmailSystemSettingKeys.EmailPublicBaseUrl, Value = "https://models.polybucket.test" });
        await DbContext.SaveChangesAsync();
        ServiceScope.ServiceProvider.GetRequiredService<IEmailSettingsResolver>().Invalidate();
        Factory.EmailTransport.Clear();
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
