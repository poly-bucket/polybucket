using System.Net;
using System.Net.Http.Headers;
using System.Text.Json;
using Shouldly;
using Xunit;

namespace PolyBucket.Api.Tests.Features.Users.GetFollowerHistory;

[Collection("TestCollection")]
public class GetFollowerHistoryIntegrationTests : BaseIntegrationTest
{
    public GetFollowerHistoryIntegrationTests(TestCollectionFixture testFixture) : base(testFixture)
    {
    }

    [Fact(DisplayName = "When days is not 7, 30, or 90, follower history returns 400.")]
    public async Task GetFollowerHistory_InvalidDays_ReturnsBadRequest()
    {
        // Arrange
        await ResetStateAsync();
        var owner = await CreateTestUser("follower-history-days@test.com");
        var client = await ClientFor(owner.Email);

        // Act
        var response = await client.GetAsync($"/api/users/{owner.Id}/followers/history?days=14");

        // Assert
        response.StatusCode.ShouldBe(HttpStatusCode.BadRequest);
        (await response.Content.ReadAsStringAsync()).ShouldContain("Days must be 7, 30, or 90");
    }

    [Fact(DisplayName = "When the history user does not exist, follower history returns 404.")]
    public async Task GetFollowerHistory_MissingUser_ReturnsNotFound()
    {
        // Arrange
        await ResetStateAsync();
        var owner = await CreateTestUser("follower-history-missing@test.com");
        var client = await ClientFor(owner.Email);

        // Act
        var response = await client.GetAsync($"/api/users/{Guid.NewGuid()}/followers/history?days=7");

        // Assert
        response.StatusCode.ShouldBe(HttpStatusCode.NotFound);
    }

    [Fact(DisplayName = "When a user follows and unfollows, the owner follower history count changes.")]
    public async Task GetFollowerHistory_FollowAndUnfollow_ChangesCount()
    {
        // Arrange
        await ResetStateAsync();
        var owner = await CreateTestUser("follower-history-owner@test.com");
        var follower = await CreateTestUser("follower-history-fan@test.com");
        var followerClient = await ClientFor(follower.Email);
        (await followerClient.PostAsync($"/api/users/{owner.Id}/follow", null)).StatusCode.ShouldBe(HttpStatusCode.OK);
        var ownerClient = await ClientFor(owner.Email);

        // Act
        var followed = await ownerClient.GetAsync($"/api/users/{owner.Id}/followers/history?days=7");
        (await followerClient.DeleteAsync($"/api/users/{owner.Id}/follow")).StatusCode.ShouldBe(HttpStatusCode.OK);
        var unfollowed = await ownerClient.GetAsync($"/api/users/{owner.Id}/followers/history?days=7");

        // Assert
        LastCount(await followed.Content.ReadAsStringAsync(), "followerCount").ShouldBe(1);
        LastCount(await unfollowed.Content.ReadAsStringAsync(), "followerCount").ShouldBe(0);
    }

    private static int LastCount(string json, string property)
    {
        using var document = JsonDocument.Parse(json);
        var points = document.RootElement.GetProperty("points");
        points.GetArrayLength().ShouldBe(7);
        return points[points.GetArrayLength() - 1].GetProperty(property).GetInt32();
    }

    private async Task<HttpClient> ClientFor(string email)
    {
        var client = Factory.CreateClient();
        var token = await GetAuthTokenWithClient(client, email, "TestPassword123!");
        client.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue("Bearer", token);
        return client;
    }
}
