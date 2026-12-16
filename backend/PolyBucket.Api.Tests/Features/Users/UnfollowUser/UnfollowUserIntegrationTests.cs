using System.Net;
using System.Net.Http.Headers;
using Microsoft.EntityFrameworkCore;
using Shouldly;
using Xunit;

namespace PolyBucket.Api.Tests.Features.Users.UnfollowUser;

[Collection("TestCollection")]
public class UnfollowUserIntegrationTests : BaseIntegrationTest
{
    public UnfollowUserIntegrationTests(TestCollectionFixture testFixture) : base(testFixture)
    {
    }

    [Fact(DisplayName = "When the unfollow request has no token, the API returns 401.")]
    public async Task Unfollow_NoToken_ReturnsUnauthorized()
    {
        // Arrange
        await ResetStateAsync();
        var target = await CreateTestUser("unfollow-auth-target@test.com");
        var client = Factory.CreateClient();

        // Act
        var response = await client.DeleteAsync($"/api/users/{target.Id}/follow");

        // Assert
        response.StatusCode.ShouldBe(HttpStatusCode.Unauthorized);
    }

    [Fact(DisplayName = "When the caller never followed the target, unfollow returns 200 and the count stays 0.")]
    public async Task Unfollow_NeverFollowed_ReturnsOk()
    {
        // Arrange
        await ResetStateAsync();
        var target = await CreateTestUser("unfollow-never-target@test.com");
        var caller = await CreateTestUser("unfollow-never-caller@test.com");
        var client = await ClientFor(caller.Email);

        // Act
        var response = await client.DeleteAsync($"/api/users/{target.Id}/follow");

        // Assert
        response.StatusCode.ShouldBe(HttpStatusCode.OK);
        var count = await DbContext.UserFollows.CountAsync(row =>
            row.FollowerUserId == caller.Id && row.FollowedUserId == target.Id && row.DeletedAt == null);
        count.ShouldBe(0);
    }

    [Fact(DisplayName = "When the unfollow target does not exist, the API returns 200.")]
    public async Task Unfollow_UnknownTarget_ReturnsOk()
    {
        // Arrange
        await ResetStateAsync();
        var caller = await CreateTestUser("unfollow-unknown-caller@test.com");
        var client = await ClientFor(caller.Email);

        // Act
        var response = await client.DeleteAsync($"/api/users/{Guid.NewGuid()}/follow");

        // Assert
        response.StatusCode.ShouldBe(HttpStatusCode.OK);
    }

    [Fact(DisplayName = "When the caller unfollows twice, the second call stays 200.")]
    public async Task Unfollow_SecondCall_ReturnsOk()
    {
        // Arrange
        await ResetStateAsync();
        var target = await CreateTestUser("unfollow-twice-target@test.com");
        var caller = await CreateTestUser("unfollow-twice-caller@test.com");
        var client = await ClientFor(caller.Email);
        (await client.PostAsync($"/api/users/{target.Id}/follow", null)).StatusCode.ShouldBe(HttpStatusCode.OK);

        // Act
        var first = await client.DeleteAsync($"/api/users/{target.Id}/follow");
        var second = await client.DeleteAsync($"/api/users/{target.Id}/follow");

        // Assert
        first.StatusCode.ShouldBe(HttpStatusCode.OK);
        second.StatusCode.ShouldBe(HttpStatusCode.OK);
        var active = await DbContext.UserFollows.CountAsync(row =>
            row.FollowerUserId == caller.Id && row.FollowedUserId == target.Id && row.DeletedAt == null);
        active.ShouldBe(0);
    }

    private async Task<HttpClient> ClientFor(string email)
    {
        var client = Factory.CreateClient();
        var token = await GetAuthTokenWithClient(client, email, "TestPassword123!");
        client.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue("Bearer", token);
        return client;
    }
}
