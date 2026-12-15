using System.Net;
using System.Net.Http.Json;
using PolyBucket.Api.Features.ACL.Domain;
using PolyBucket.Api.Tests;
using PolyBucket.Api.Tests.Features.ACL;
using Shouldly;
using Xunit;

namespace PolyBucket.Api.Tests.Features.ACL.CanUserModerateUser;

[Collection("TestCollection")]
public class CanUserModerateUserIntegrationTests : AclIntegrationTest
{
    public CanUserModerateUserIntegrationTests(TestCollectionFixture testFixture) : base(testFixture)
    {
    }

    [Fact(DisplayName = "When the caller is anonymous, GET can-moderate returns Unauthorized.")]
    public async Task CanModerate_Anonymous_ReturnsUnauthorized()
    {
        // Arrange
        await ResetStateAsync();
        using var client = Factory.CreateClient();

        // Act
        var response = await client.GetAsync(Url(Guid.NewGuid(), Guid.NewGuid()));

        // Assert
        response.StatusCode.ShouldBe(HttpStatusCode.Unauthorized);
    }

    [Fact(DisplayName = "When the caller lacks view-user-details, GET can-moderate returns Forbidden.")]
    public async Task CanModerate_User_ReturnsForbidden()
    {
        // Arrange
        await ResetStateAsync();
        using var client = await ClientFor("moderate-user@test.com", "User");

        // Act
        var response = await client.GetAsync(Url(Guid.NewGuid(), Guid.NewGuid()));

        // Assert
        response.StatusCode.ShouldBe(HttpStatusCode.Forbidden);
    }

    [Fact(DisplayName = "When both users are admins, can-moderate is true.")]
    public async Task CanModerate_AdminVersusAdmin_ReturnsTrue()
    {
        // Arrange
        await ResetStateAsync();
        var first = await CreateTestUser("moderate-admin-a@test.com", Password);
        var second = await CreateTestUser("moderate-admin-b@test.com", Password);
        var admin = await AclIntegrationUsers.RequireRole(DbContext, "Admin");
        await AclIntegrationUsers.SetPrimaryRole(DbContext, first.Id, admin.Id);
        await AclIntegrationUsers.SetPrimaryRole(DbContext, second.Id, admin.Id);
        using var client = await AuthorizedClient("moderate-admin-a@test.com");

        // Act
        var body = await client.GetFromJsonAsync<ModerationBody>(Url(first.Id, second.Id));

        // Assert
        body.ShouldNotBeNull();
        body.CanModerate.ShouldBeTrue();
    }

    [Fact(DisplayName = "When a user checks an admin, can-moderate is false.")]
    public async Task CanModerate_UserVersusAdmin_ReturnsFalse()
    {
        // Arrange
        await ResetStateAsync();
        var user = await CreateTestUser("moderate-plain@test.com", Password);
        var adminUser = await CreateTestUser("moderate-target-admin@test.com", Password);
        await AclIntegrationUsers.SetPrimaryRole(DbContext, adminUser.Id, (await AclIntegrationUsers.RequireRole(DbContext, "Admin")).Id);
        using var client = await ClientFor("moderate-reader@test.com", "Admin");

        // Act
        var body = await client.GetFromJsonAsync<ModerationBody>(Url(user.Id, adminUser.Id));

        // Assert
        body.ShouldNotBeNull();
        body.CanModerate.ShouldBeFalse();
    }

    [Fact(DisplayName = "When a moderator holds moderate-users, can-moderate is true for a user.")]
    public async Task CanModerate_ModeratorWithPermission_ReturnsTrue()
    {
        // Arrange
        await ResetStateAsync();
        var moderatorRole = await AclIntegrationUsers.RequireRole(DbContext, "Moderator");
        await AclIntegrationUsers.Grant(DbContext, moderatorRole.Id, PermissionConstants.MODERATION_MODERATE_USERS);
        var moderator = await CreateTestUser("moderate-mod@test.com", Password);
        await AclIntegrationUsers.SetPrimaryRole(DbContext, moderator.Id, moderatorRole.Id);
        var target = await CreateTestUser("moderate-member@test.com", Password);
        using var client = await ClientFor("moderate-check@test.com", "Admin");

        // Act
        var body = await client.GetFromJsonAsync<ModerationBody>(Url(moderator.Id, target.Id));

        // Assert
        body.ShouldNotBeNull();
        body.CanModerate.ShouldBeTrue();
    }

    [Fact(DisplayName = "When the user ids are unknown, can-moderate is false and the roles are Unknown.")]
    public async Task CanModerate_UnknownUsers_ReturnsFalse()
    {
        // Arrange
        await ResetStateAsync();
        using var client = await ClientFor("moderate-unknown@test.com", "Admin");

        // Act
        var body = await client.GetFromJsonAsync<ModerationBody>(Url(Guid.NewGuid(), Guid.NewGuid()));

        // Assert
        body.ShouldNotBeNull();
        body.CanModerate.ShouldBeFalse();
        body.ModeratorRole.ShouldBe("Unknown");
        body.TargetRole.ShouldBe("Unknown");
    }

    private static string Url(Guid moderatorId, Guid targetUserId) =>
        $"/api/admin/user-permissions/{moderatorId}/can-moderate/{targetUserId}";
}
