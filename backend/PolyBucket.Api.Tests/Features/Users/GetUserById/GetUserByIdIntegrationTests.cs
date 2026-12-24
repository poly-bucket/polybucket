using System.Net;
using System.Net.Http.Headers;
using System.Text.Json;
using PolyBucket.Api.Features.ACL.Domain;
using PolyBucket.Api.Tests.Features.ACL;
using Shouldly;
using Xunit;

namespace PolyBucket.Api.Tests.Features.Users.GetUserById;

[Collection("TestCollection")]
public class GetUserByIdIntegrationTests : BaseIntegrationTest
{
    public GetUserByIdIntegrationTests(TestCollectionFixture testFixture) : base(testFixture)
    {
    }

    [Fact(DisplayName = "When get user by id has no token, the API returns 401.")]
    public async Task GetUserById_NoToken_ReturnsUnauthorized()
    {
        // Arrange
        await ResetStateAsync();
        var user = await CreateTestUser("byid-auth@test.com");
        var client = Factory.CreateClient();

        // Act
        var response = await client.GetAsync($"/api/users/{user.Id}");

        // Assert
        response.StatusCode.ShouldBe(HttpStatusCode.Unauthorized);
    }

    [Fact(DisplayName = "When the user id does not exist, the API returns 404.")]
    public async Task GetUserById_UnknownUser_ReturnsNotFound()
    {
        // Arrange
        await ResetStateAsync();
        var caller = await CreateTestUser("byid-missing@test.com");
        var client = await ClientFor(caller.Email);

        // Act
        var response = await client.GetAsync($"/api/users/{Guid.NewGuid()}");

        // Assert
        response.StatusCode.ShouldBe(HttpStatusCode.NotFound);
    }

    [Fact(DisplayName = "When show email is disabled, another user does not receive email.")]
    public async Task GetUserById_ShowEmailOff_Stranger_EmailNull()
    {
        // Arrange
        await ResetStateAsync();
        var caller = await CreateTestUser("byid-email-caller@test.com");
        var target = await CreateTestUser("byid-email-target@test.com");
        target.ShowEmail = false;
        target.IsProfilePublic = true;
        await DbContext.SaveChangesAsync();
        var client = await ClientFor(caller.Email);

        // Act
        var response = await client.GetAsync($"/api/users/{target.Id}");
        var json = await response.Content.ReadAsStringAsync();

        // Assert
        response.StatusCode.ShouldBe(HttpStatusCode.OK);
        using var doc = JsonDocument.Parse(json);
        doc.RootElement.GetProperty("email").ValueKind.ShouldBe(JsonValueKind.Null);
    }

    [Fact(DisplayName = "When the profile is private, another user receives only the username.")]
    public async Task GetUserById_PrivateProfile_Stranger_LimitedFields()
    {
        // Arrange
        await ResetStateAsync();
        var caller = await CreateTestUser("byid-private-caller@test.com");
        var target = await CreateTestUser("byid-private-target@test.com");
        target.IsProfilePublic = false;
        target.FirstName = "Hidden";
        target.LastName = "User";
        await DbContext.SaveChangesAsync();
        var client = await ClientFor(caller.Email);

        // Act
        var response = await client.GetAsync($"/api/users/{target.Id}");
        var json = await response.Content.ReadAsStringAsync();

        // Assert
        response.StatusCode.ShouldBe(HttpStatusCode.OK);
        using var doc = JsonDocument.Parse(json);
        doc.RootElement.GetProperty("username").GetString().ShouldBe(target.Username);
        doc.RootElement.GetProperty("email").ValueKind.ShouldBe(JsonValueKind.Null);
        doc.RootElement.GetProperty("firstName").ValueKind.ShouldBe(JsonValueKind.Null);
        doc.RootElement.GetProperty("lastName").ValueKind.ShouldBe(JsonValueKind.Null);
    }

    [Fact(DisplayName = "When the caller is the target user, email is returned.")]
    public async Task GetUserById_Self_ReturnsEmail()
    {
        // Arrange
        await ResetStateAsync();
        var target = await CreateTestUser("byid-self@test.com");
        target.ShowEmail = false;
        await DbContext.SaveChangesAsync();
        var client = await ClientFor(target.Email);

        // Act
        var response = await client.GetAsync($"/api/users/{target.Id}");
        var json = await response.Content.ReadAsStringAsync();

        // Assert
        response.StatusCode.ShouldBe(HttpStatusCode.OK);
        using var doc = JsonDocument.Parse(json);
        doc.RootElement.GetProperty("email").GetString().ShouldBe(target.Email);
    }

    [Fact(DisplayName = "When the caller has admin view user details, email is returned.")]
    public async Task GetUserById_AdminView_ReturnsEmail()
    {
        // Arrange
        await ResetStateAsync();
        var target = await CreateTestUser("byid-admin-target@test.com");
        target.ShowEmail = false;
        var viewer = await CreateTestUser("byid-admin-viewer@test.com");
        var role = await AclIntegrationUsers.AddRole(DbContext, ($"Adm{Guid.NewGuid():N}")[..12], 50);
        await AclIntegrationUsers.Grant(DbContext, role.Id, PermissionConstants.ADMIN_VIEW_USER_DETAILS);
        await AclIntegrationUsers.SetPrimaryRole(DbContext, viewer.Id, role.Id);
        await DbContext.SaveChangesAsync();
        var client = await ClientFor(viewer.Email);

        // Act
        var response = await client.GetAsync($"/api/users/{target.Id}");
        var json = await response.Content.ReadAsStringAsync();

        // Assert
        response.StatusCode.ShouldBe(HttpStatusCode.OK);
        using var doc = JsonDocument.Parse(json);
        doc.RootElement.GetProperty("email").GetString().ShouldBe(target.Email);
    }

    [Fact(DisplayName = "When the user is soft-deleted, the API returns 404.")]
    public async Task GetUserById_SoftDeleted_ReturnsNotFound()
    {
        // Arrange
        await ResetStateAsync();
        var caller = await CreateTestUser("byid-deleted-caller@test.com");
        var target = await CreateTestUser("byid-deleted-target@test.com");
        target.DeletedAt = DateTime.UtcNow;
        await DbContext.SaveChangesAsync();
        var client = await ClientFor(caller.Email);

        // Act
        var response = await client.GetAsync($"/api/users/{target.Id}");

        // Assert
        response.StatusCode.ShouldBe(HttpStatusCode.NotFound);
    }

    [Fact(DisplayName = "When an authenticated caller loads a user, the response has no password hash.")]
    public async Task GetUserById_Authenticated_OmitsPasswordHash()
    {
        // Arrange
        await ResetStateAsync();
        var caller = await CreateTestUser("byid-caller@test.com");
        var target = await CreateTestUser("byid-target@test.com");
        var client = await ClientFor(caller.Email);

        // Act
        var response = await client.GetAsync($"/api/users/{target.Id}");

        // Assert
        response.StatusCode.ShouldBe(HttpStatusCode.OK);
        var body = await response.Content.ReadAsStringAsync();
        body.ShouldContain(target.Username);
        body.ShouldNotContain("passwordHash");
        body.ShouldNotContain(target.PasswordHash);
    }

    private async Task<HttpClient> ClientFor(string email)
    {
        var client = Factory.CreateClient();
        var token = await GetAuthTokenWithClient(client, email, "TestPassword123!");
        client.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue("Bearer", token);
        return client;
    }
}
