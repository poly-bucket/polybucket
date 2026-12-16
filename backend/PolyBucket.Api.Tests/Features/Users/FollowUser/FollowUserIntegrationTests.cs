using System.Net;
using System.Net.Http.Headers;
using Microsoft.EntityFrameworkCore;
using Shouldly;
using Xunit;

namespace PolyBucket.Api.Tests.Features.Users.FollowUser;

[Collection("TestCollection")]
public class FollowUserIntegrationTests : BaseIntegrationTest
{
    public FollowUserIntegrationTests(TestCollectionFixture testFixture) : base(testFixture)
    {
    }

    [Fact(DisplayName = "When the follow request has no token, the API returns 401.")]
    public async Task Follow_NoToken_ReturnsUnauthorized()
    {
        // Arrange
        await ResetStateAsync();
        var target = await CreateTestUser("follow-auth-target@test.com");
        var client = Factory.CreateClient();

        // Act
        var response = await client.PostAsync($"/api/users/{target.Id}/follow", null);

        // Assert
        response.StatusCode.ShouldBe(HttpStatusCode.Unauthorized);
    }

    [Fact(DisplayName = "When a user follows themselves, the API returns 400.")]
    public async Task Follow_Self_ReturnsBadRequest()
    {
        // Arrange
        await ResetStateAsync();
        var user = await CreateTestUser("follow-self@test.com");
        var client = await ClientFor(user.Email);

        // Act
        var response = await client.PostAsync($"/api/users/{user.Id}/follow", null);

        // Assert
        response.StatusCode.ShouldBe(HttpStatusCode.BadRequest);
        (await response.Content.ReadAsStringAsync()).ShouldContain("You cannot follow yourself");
    }

    [Fact(DisplayName = "When the follow target does not exist, the API returns 404.")]
    public async Task Follow_UnknownUser_ReturnsNotFound()
    {
        // Arrange
        await ResetStateAsync();
        var user = await CreateTestUser("follow-missing@test.com");
        var client = await ClientFor(user.Email);

        // Act
        var response = await client.PostAsync($"/api/users/{Guid.NewGuid()}/follow", null);

        // Assert
        response.StatusCode.ShouldBe(HttpStatusCode.NotFound);
    }

    [Fact(DisplayName = "When the follow target is banned, the API returns 403.")]
    public async Task Follow_BannedTarget_ReturnsForbidden()
    {
        // Arrange
        await ResetStateAsync();
        var target = await CreateTestUser("follow-banned@test.com");
        target.IsBanned = true;
        await DbContext.SaveChangesAsync();
        var follower = await CreateTestUser("follow-banned-fan@test.com");
        var client = await ClientFor(follower.Email);

        // Act
        var response = await client.PostAsync($"/api/users/{target.Id}/follow", null);

        // Assert
        response.StatusCode.ShouldBe(HttpStatusCode.Forbidden);
        (await response.Content.ReadAsStringAsync()).ShouldContain("This user cannot be followed");
    }

    [Fact(DisplayName = "When the caller follows the same user twice, one active row remains.")]
    public async Task Follow_SecondFollow_KeepsOneRow()
    {
        // Arrange
        await ResetStateAsync();
        var target = await CreateTestUser("follow-twice-target@test.com");
        var follower = await CreateTestUser("follow-twice-fan@test.com");
        var client = await ClientFor(follower.Email);

        // Act
        var first = await client.PostAsync($"/api/users/{target.Id}/follow", null);
        var second = await client.PostAsync($"/api/users/{target.Id}/follow", null);

        // Assert
        first.StatusCode.ShouldBe(HttpStatusCode.OK);
        second.StatusCode.ShouldBe(HttpStatusCode.OK);
        var count = await DbContext.UserFollows.CountAsync(row =>
            row.FollowerUserId == follower.Id
            && row.FollowedUserId == target.Id
            && row.DeletedAt == null);
        count.ShouldBe(1);
    }

    private async Task<HttpClient> ClientFor(string email)
    {
        var client = Factory.CreateClient();
        var token = await GetAuthTokenWithClient(client, email, "TestPassword123!");
        client.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue("Bearer", token);
        return client;
    }
}
