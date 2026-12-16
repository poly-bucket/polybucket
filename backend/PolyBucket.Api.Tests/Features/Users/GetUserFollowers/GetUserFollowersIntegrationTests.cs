using System.Net;
using System.Net.Http.Headers;
using System.Text.Json;
using Microsoft.EntityFrameworkCore;
using PolyBucket.Api.Features.Users.GetUserFollowers.Domain;
using PolyBucket.Api.Middleware;
using PolyBucket.Api.Tests.Features.ACL;
using PolyBucket.Api.Tests.Features.Authentication;
using PolyBucket.Database.Entities.Users;
using Shouldly;
using Xunit;

namespace PolyBucket.Api.Tests.Features.Users.GetUserFollowers;

[Collection("TestCollection")]
public class GetUserFollowersIntegrationTests : BaseIntegrationTest
{
    public GetUserFollowersIntegrationTests(TestCollectionFixture testFixture) : base(testFixture)
    {
    }

    [Fact(DisplayName = "When a profile is public, an anonymous caller sees the follower list.")]
    public async Task GetFollowers_AnonymousPublic_ReturnsFollower()
    {
        // Arrange
        await ResetStateAsync();
        var target = await CreateTestUser("followers-target@test.com");
        var follower = await CreateTestUser("followers-fan@test.com");
        await AddFollow(follower.Id, target.Id);
        var client = Factory.CreateClient();

        // Act
        var response = await client.GetAsync($"/api/users/{target.Id}/followers");

        // Assert
        response.StatusCode.ShouldBe(HttpStatusCode.OK);
        var page = await ReadPage(response);
        page.TotalCount.ShouldBe(1);
        page.Users.ShouldContain(user => user.Id == follower.Id);
    }

    [Fact(DisplayName = "When a profile is private, a stranger receives 404.")]
    public async Task GetFollowers_PrivateStranger_ReturnsNotFound()
    {
        // Arrange
        await ResetStateAsync();
        var target = await CreateTestUser("followers-private@test.com");
        target.IsProfilePublic = false;
        await DbContext.SaveChangesAsync();
        var stranger = await CreateTestUser("followers-stranger@test.com");
        var client = await ClientFor(stranger.Email);

        // Act
        var response = await client.GetAsync($"/api/users/{target.Id}/followers");

        // Assert
        response.StatusCode.ShouldBe(HttpStatusCode.NotFound);
        (await response.Content.ReadAsStringAsync()).ShouldContain("User not found");
    }

    [Fact(DisplayName = "When a profile is private, the owner sees the follower list.")]
    public async Task GetFollowers_PrivateOwner_ReturnsOk()
    {
        // Arrange
        await ResetStateAsync();
        var owner = await CreateTestUser("followers-owner@test.com");
        owner.IsProfilePublic = false;
        await DbContext.SaveChangesAsync();
        var follower = await CreateTestUser("followers-owner-fan@test.com");
        await AddFollow(follower.Id, owner.Id);
        var client = await ClientFor(owner.Email);

        // Act
        var response = await client.GetAsync($"/api/users/{owner.Id}/followers");

        // Assert
        response.StatusCode.ShouldBe(HttpStatusCode.OK);
        (await ReadPage(response)).Users.ShouldContain(user => user.Id == follower.Id);
    }

    [Fact(DisplayName = "When a profile is private, an admin sees the follower list.")]
    public async Task GetFollowers_PrivateAdmin_ReturnsOk()
    {
        // Arrange
        await ResetStateAsync();
        var target = await CreateTestUser("followers-admin-target@test.com");
        target.IsProfilePublic = false;
        await DbContext.SaveChangesAsync();
        var follower = await CreateTestUser("followers-admin-fan@test.com");
        await AddFollow(follower.Id, target.Id);
        var admin = await CreateTestUser("followers-admin@test.com");
        var adminRole = await AclIntegrationUsers.RequireRole(DbContext, "Admin");
        await AclIntegrationUsers.SetPrimaryRole(DbContext, admin.Id, adminRole.Id);
        var client = await ClientFor(admin.Email);

        // Act
        var response = await client.GetAsync($"/api/users/{target.Id}/followers");

        // Assert
        response.StatusCode.ShouldBe(HttpStatusCode.OK);
        (await ReadPage(response)).TotalCount.ShouldBe(1);
    }

    [Fact(DisplayName = "When the caller uses the username route, the follower list is returned.")]
    public async Task GetFollowers_ByUsername_ReturnsOk()
    {
        // Arrange
        await ResetStateAsync();
        var target = await CreateTestUser("followers-name@test.com");
        var follower = await CreateTestUser("followers-name-fan@test.com");
        await AddFollow(follower.Id, target.Id);
        var client = Factory.CreateClient();

        // Act
        var response = await client.GetAsync($"/api/users/profile/{target.Username}/followers");

        // Assert
        response.StatusCode.ShouldBe(HttpStatusCode.OK);
        (await ReadPage(response)).Users.ShouldContain(user => user.Id == follower.Id);
    }

    [Fact(DisplayName = "When the target user is deleted, the follower list returns 404.")]
    public async Task GetFollowers_DeletedTarget_ReturnsNotFound()
    {
        // Arrange
        await ResetStateAsync();
        var target = await CreateTestUser("followers-deleted@test.com");
        target.DeletedAt = DateTime.UtcNow;
        await DbContext.SaveChangesAsync();
        var client = Factory.CreateClient();

        // Act
        var response = await client.GetAsync($"/api/users/{target.Id}/followers");

        // Assert
        response.StatusCode.ShouldBe(HttpStatusCode.NotFound);
    }

    [Fact(DisplayName = "When a follower account is soft-deleted, that follower is absent from the list.")]
    public async Task GetFollowers_SoftDeletedFollower_IsAbsent()
    {
        // Arrange
        await ResetStateAsync();
        var target = await CreateTestUser("followers-live-target@test.com");
        var deleted = await CreateTestUser("followers-deleted-fan@test.com");
        var active = await CreateTestUser("followers-live-fan@test.com");
        await AddFollow(deleted.Id, target.Id);
        await AddFollow(active.Id, target.Id);
        deleted.DeletedAt = DateTime.UtcNow;
        await DbContext.SaveChangesAsync();
        var client = Factory.CreateClient();

        // Act
        var response = await client.GetAsync($"/api/users/{target.Id}/followers");

        // Assert
        var page = await ReadPage(response);
        page.Users.ShouldNotContain(user => user.Id == deleted.Id);
        page.Users.ShouldContain(user => user.Id == active.Id);
    }

    [Fact(DisplayName = "When a follower is banned, that follower stays on the list.")]
    public async Task GetFollowers_BannedFollower_StaysOnList()
    {
        // Arrange
        await ResetStateAsync();
        var target = await CreateTestUser("followers-ban-target@test.com");
        var banned = await CreateTestUser("followers-banned-fan@test.com");
        await AddFollow(banned.Id, target.Id);
        banned.IsBanned = true;
        await DbContext.SaveChangesAsync();
        var client = Factory.CreateClient();

        // Act
        var response = await client.GetAsync($"/api/users/{target.Id}/followers");

        // Assert
        (await ReadPage(response)).Users.ShouldContain(user => user.Id == banned.Id);
    }

    [Fact(DisplayName = "When the page is past the end, the follower list is empty.")]
    public async Task GetFollowers_PagePastEnd_ReturnsEmptyPage()
    {
        // Arrange
        await ResetStateAsync();
        var target = await CreateTestUser("followers-page-target@test.com");
        var follower = await CreateTestUser("followers-page-fan@test.com");
        await AddFollow(follower.Id, target.Id);
        var client = Factory.CreateClient();

        // Act
        var response = await client.GetAsync($"/api/users/{target.Id}/followers?page=2&pageSize=20");

        // Assert
        response.StatusCode.ShouldBe(HttpStatusCode.OK);
        var page = await ReadPage(response);
        page.Users.ShouldBeEmpty();
        page.TotalCount.ShouldBe(1);
    }

    [Fact(DisplayName = "When the site is private, an anonymous follower list returns 401 with the site access marker.")]
    public async Task GetFollowers_PrivateSiteAnonymous_ReturnsUnauthorized()
    {
        // Arrange
        await ResetStateAsync();
        await AuthHostSupport.SetPublicBrowsingAsync(DbContext, ServiceScope.ServiceProvider, false);
        var client = Factory.CreateClient();

        // Act
        var response = await client.GetAsync($"/api/users/{Guid.NewGuid()}/followers");

        // Assert
        response.StatusCode.ShouldBe(HttpStatusCode.Unauthorized);
        response.Headers.GetValues(PrivateSiteAccessMiddleware.MarkerHeader).Single()
            .ShouldBe(PrivateSiteAccessMiddleware.MarkerValue);
    }

    private async Task<HttpClient> ClientFor(string email)
    {
        var client = Factory.CreateClient();
        var token = await GetAuthTokenWithClient(client, email, "TestPassword123!");
        client.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue("Bearer", token);
        return client;
    }

    private async Task AddFollow(Guid followerId, Guid followedId)
    {
        var now = DateTime.UtcNow;
        DbContext.UserFollows.Add(new UserFollow
        {
            Id = Guid.NewGuid(),
            FollowerUserId = followerId,
            FollowedUserId = followedId,
            CreatedAt = now,
            CreatedById = followerId,
            UpdatedAt = now,
            UpdatedById = followerId
        });
        await DbContext.SaveChangesAsync();
    }

    private static async Task<GetUserFollowListResult> ReadPage(HttpResponseMessage response)
    {
        var page = JsonSerializer.Deserialize<GetUserFollowListResult>(
            await response.Content.ReadAsStringAsync(),
            new JsonSerializerOptions { PropertyNameCaseInsensitive = true });
        page.ShouldNotBeNull();
        return page!;
    }
}
