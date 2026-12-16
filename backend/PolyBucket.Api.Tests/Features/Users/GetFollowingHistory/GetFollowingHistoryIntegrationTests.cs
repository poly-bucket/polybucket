using System.Net;
using System.Net.Http.Headers;
using System.Text.Json;
using Shouldly;
using Xunit;

namespace PolyBucket.Api.Tests.Features.Users.GetFollowingHistory;

[Collection("TestCollection")]
public class GetFollowingHistoryIntegrationTests : BaseIntegrationTest
{
    public GetFollowingHistoryIntegrationTests(TestCollectionFixture testFixture) : base(testFixture)
    {
    }

    [Fact(DisplayName = "When another user requests following history, the API returns 403.")]
    public async Task GetFollowingHistory_OtherUser_ReturnsForbidden()
    {
        // Arrange
        await ResetStateAsync();
        var owner = await CreateTestUser("following-history-owner@test.com");
        var other = await CreateTestUser("following-history-other@test.com");
        var client = await ClientFor(other.Email);

        // Act
        var response = await client.GetAsync($"/api/users/{owner.Id}/following/history?days=7");

        // Assert
        response.StatusCode.ShouldBe(HttpStatusCode.Forbidden);
    }

    [Fact(DisplayName = "When days is not 7, 30, or 90, following history returns 400.")]
    public async Task GetFollowingHistory_InvalidDays_ReturnsBadRequest()
    {
        // Arrange
        await ResetStateAsync();
        var owner = await CreateTestUser("following-history-days@test.com");
        var client = await ClientFor(owner.Email);

        // Act
        var response = await client.GetAsync($"/api/users/{owner.Id}/following/history?days=14");

        // Assert
        response.StatusCode.ShouldBe(HttpStatusCode.BadRequest);
    }

    [Fact(DisplayName = "When the history user does not exist, following history returns 404.")]
    public async Task GetFollowingHistory_MissingUser_ReturnsNotFound()
    {
        // Arrange
        await ResetStateAsync();
        var owner = await CreateTestUser("following-history-missing@test.com");
        var client = await ClientFor(owner.Email);

        // Act
        var response = await client.GetAsync($"/api/users/{Guid.NewGuid()}/following/history?days=7");

        // Assert
        response.StatusCode.ShouldBe(HttpStatusCode.NotFound);
    }

    [Fact(DisplayName = "When the owner follows and unfollows, the following history count changes.")]
    public async Task GetFollowingHistory_FollowAndUnfollow_ChangesCount()
    {
        // Arrange
        await ResetStateAsync();
        var owner = await CreateTestUser("following-history-count@test.com");
        var target = await CreateTestUser("following-history-target@test.com");
        var client = await ClientFor(owner.Email);
        (await client.PostAsync($"/api/users/{target.Id}/follow", null)).StatusCode.ShouldBe(HttpStatusCode.OK);

        // Act
        var followed = await client.GetAsync($"/api/users/{owner.Id}/following/history?days=7");
        (await client.DeleteAsync($"/api/users/{target.Id}/follow")).StatusCode.ShouldBe(HttpStatusCode.OK);
        var unfollowed = await client.GetAsync($"/api/users/{owner.Id}/following/history?days=7");

        // Assert
        followed.StatusCode.ShouldBe(HttpStatusCode.OK);
        LastCount(await followed.Content.ReadAsStringAsync()).ShouldBe(1);
        LastCount(await unfollowed.Content.ReadAsStringAsync()).ShouldBe(0);
    }

    private static int LastCount(string json)
    {
        using var document = JsonDocument.Parse(json);
        var points = document.RootElement.GetProperty("points");
        points.GetArrayLength().ShouldBe(7);
        return points[points.GetArrayLength() - 1].GetProperty("followingCount").GetInt32();
    }

    private async Task<HttpClient> ClientFor(string email)
    {
        var client = Factory.CreateClient();
        var token = await GetAuthTokenWithClient(client, email, "TestPassword123!");
        client.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue("Bearer", token);
        return client;
    }
}
