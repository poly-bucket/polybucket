using System.Net;
using System.Net.Http.Headers;
using System.Text.Json;
using PolyBucket.Api.Features.Users.GetUserFollowing.Domain;
using PolyBucket.Api.Tests.Features.ACL;
using PolyBucket.Database.Entities.Users;
using Shouldly;
using Xunit;

namespace PolyBucket.Api.Tests.Features.Users.GetUserFollowing;

[Collection("TestCollection")]
public class GetUserFollowingIntegrationTests : BaseIntegrationTest
{
    public GetUserFollowingIntegrationTests(TestCollectionFixture testFixture) : base(testFixture)
    {
    }

    [Fact(DisplayName = "When a profile is public, an anonymous caller sees the following list.")]
    public async Task GetFollowing_AnonymousPublic_ReturnsFollowedUser()
    {
        // Arrange
        await ResetStateAsync();
        var subject = await CreateTestUser("following-subject@test.com");
        var maker = await CreateTestUser("following-maker@test.com");
        await AddFollow(subject.Id, maker.Id);
        var client = Factory.CreateClient();

        // Act
        var response = await client.GetAsync($"/api/users/{subject.Id}/following");

        // Assert
        response.StatusCode.ShouldBe(HttpStatusCode.OK);
        var page = await ReadPage(response);
        page.TotalCount.ShouldBe(1);
        page.Users.ShouldContain(user => user.Id == maker.Id);
    }

    [Fact(DisplayName = "When a profile is private, a stranger receives 404 for the following list.")]
    public async Task GetFollowing_PrivateStranger_ReturnsNotFound()
    {
        // Arrange
        await ResetStateAsync();
        var subject = await CreateTestUser("following-private@test.com");
        subject.IsProfilePublic = false;
        await DbContext.SaveChangesAsync();
        var stranger = await CreateTestUser("following-stranger@test.com");
        var client = await ClientFor(stranger.Email);

        // Act
        var response = await client.GetAsync($"/api/users/{subject.Id}/following");

        // Assert
        response.StatusCode.ShouldBe(HttpStatusCode.NotFound);
        (await response.Content.ReadAsStringAsync()).ShouldContain("User not found");
    }

    [Fact(DisplayName = "When a profile is private, the owner sees the following list.")]
    public async Task GetFollowing_PrivateOwner_ReturnsOk()
    {
        // Arrange
        await ResetStateAsync();
        var owner = await CreateTestUser("following-owner@test.com");
        owner.IsProfilePublic = false;
        await DbContext.SaveChangesAsync();
        var maker = await CreateTestUser("following-owner-maker@test.com");
        await AddFollow(owner.Id, maker.Id);
        var client = await ClientFor(owner.Email);

        // Act
        var response = await client.GetAsync($"/api/users/{owner.Id}/following");

        // Assert
        response.StatusCode.ShouldBe(HttpStatusCode.OK);
        (await ReadPage(response)).Users.ShouldContain(user => user.Id == maker.Id);
    }

    [Fact(DisplayName = "When a profile is private, an admin sees the following list.")]
    public async Task GetFollowing_PrivateAdmin_ReturnsOk()
    {
        // Arrange
        await ResetStateAsync();
        var subject = await CreateTestUser("following-admin-subject@test.com");
        subject.IsProfilePublic = false;
        await DbContext.SaveChangesAsync();
        var maker = await CreateTestUser("following-admin-maker@test.com");
        await AddFollow(subject.Id, maker.Id);
        var admin = await CreateTestUser("following-admin@test.com");
        var adminRole = await AclIntegrationUsers.RequireRole(DbContext, "Admin");
        await AclIntegrationUsers.SetPrimaryRole(DbContext, admin.Id, adminRole.Id);
        var client = await ClientFor(admin.Email);

        // Act
        var response = await client.GetAsync($"/api/users/{subject.Id}/following");

        // Assert
        response.StatusCode.ShouldBe(HttpStatusCode.OK);
        (await ReadPage(response)).TotalCount.ShouldBe(1);
    }

    [Fact(DisplayName = "When the caller uses the username route, the following list is returned.")]
    public async Task GetFollowing_ByUsername_ReturnsOk()
    {
        // Arrange
        await ResetStateAsync();
        var subject = await CreateTestUser("following-name@test.com");
        var maker = await CreateTestUser("following-name-maker@test.com");
        await AddFollow(subject.Id, maker.Id);
        var client = Factory.CreateClient();

        // Act
        var response = await client.GetAsync($"/api/users/profile/{subject.Username}/following");

        // Assert
        response.StatusCode.ShouldBe(HttpStatusCode.OK);
        (await ReadPage(response)).Users.ShouldContain(user => user.Id == maker.Id);
    }

    [Fact(DisplayName = "When the subject user is deleted, the following list returns 404.")]
    public async Task GetFollowing_DeletedSubject_ReturnsNotFound()
    {
        // Arrange
        await ResetStateAsync();
        var subject = await CreateTestUser("following-deleted@test.com");
        subject.DeletedAt = DateTime.UtcNow;
        await DbContext.SaveChangesAsync();
        var client = Factory.CreateClient();

        // Act
        var response = await client.GetAsync($"/api/users/{subject.Id}/following");

        // Assert
        response.StatusCode.ShouldBe(HttpStatusCode.NotFound);
    }

    [Fact(DisplayName = "When a followed account is soft-deleted, that account is absent from the following list.")]
    public async Task GetFollowing_SoftDeletedFollowedUser_IsAbsent()
    {
        // Arrange
        await ResetStateAsync();
        var subject = await CreateTestUser("following-live-subject@test.com");
        var deleted = await CreateTestUser("following-deleted-maker@test.com");
        var active = await CreateTestUser("following-live-maker@test.com");
        await AddFollow(subject.Id, deleted.Id);
        await AddFollow(subject.Id, active.Id);
        deleted.DeletedAt = DateTime.UtcNow;
        await DbContext.SaveChangesAsync();
        var client = Factory.CreateClient();

        // Act
        var response = await client.GetAsync($"/api/users/{subject.Id}/following");

        // Assert
        var page = await ReadPage(response);
        page.Users.ShouldNotContain(user => user.Id == deleted.Id);
        page.Users.ShouldContain(user => user.Id == active.Id);
    }

    [Fact(DisplayName = "When a followed user is banned, that user stays on the following list.")]
    public async Task GetFollowing_BannedFollowedUser_StaysOnList()
    {
        // Arrange
        await ResetStateAsync();
        var subject = await CreateTestUser("following-ban-subject@test.com");
        var banned = await CreateTestUser("following-banned-maker@test.com");
        await AddFollow(subject.Id, banned.Id);
        banned.IsBanned = true;
        await DbContext.SaveChangesAsync();
        var client = Factory.CreateClient();

        // Act
        var response = await client.GetAsync($"/api/users/{subject.Id}/following");

        // Assert
        (await ReadPage(response)).Users.ShouldContain(user => user.Id == banned.Id);
    }

    [Fact(DisplayName = "When the page is past the end, the following list is empty.")]
    public async Task GetFollowing_PagePastEnd_ReturnsEmptyPage()
    {
        // Arrange
        await ResetStateAsync();
        var subject = await CreateTestUser("following-page-subject@test.com");
        var maker = await CreateTestUser("following-page-maker@test.com");
        await AddFollow(subject.Id, maker.Id);
        var client = Factory.CreateClient();

        // Act
        var response = await client.GetAsync($"/api/users/{subject.Id}/following?page=2&pageSize=20");

        // Assert
        response.StatusCode.ShouldBe(HttpStatusCode.OK);
        var page = await ReadPage(response);
        page.Users.ShouldBeEmpty();
        page.TotalCount.ShouldBe(1);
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

    private static async Task<GetUserFollowingResult> ReadPage(HttpResponseMessage response)
    {
        var page = JsonSerializer.Deserialize<GetUserFollowingResult>(
            await response.Content.ReadAsStringAsync(),
            new JsonSerializerOptions { PropertyNameCaseInsensitive = true });
        page.ShouldNotBeNull();
        return page!;
    }
}
