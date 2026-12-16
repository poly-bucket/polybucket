using System.Net;
using System.Net.Http.Headers;
using Microsoft.EntityFrameworkCore;
using Shouldly;
using Xunit;

namespace PolyBucket.Api.Tests.Features.Models.RemoveModelDislike;

[Collection("TestCollection")]
public class RemoveModelDislikeIntegrationTests : BaseIntegrationTest
{
    public RemoveModelDislikeIntegrationTests(TestCollectionFixture testFixture) : base(testFixture)
    {
    }

    [Fact(DisplayName = "When removing a dislike without authentication, the endpoint returns Unauthorized.")]
    public async Task RemoveDislike_Anonymous_ReturnsUnauthorized()
    {
        // Arrange
        await ResetStateAsync();
        var client = Factory.CreateClient();

        // Act
        var response = await client.DeleteAsync($"/api/models/{Guid.NewGuid()}/dislike");

        // Assert
        response.StatusCode.ShouldBe(HttpStatusCode.Unauthorized);
    }

    [Fact(DisplayName = "When the remove dislike route id is not a guid, the endpoint returns BadRequest.")]
    public async Task RemoveDislike_BadRouteId_ReturnsBadRequest()
    {
        // Arrange
        await ResetStateAsync();
        var client = await AuthorizedClient();

        // Act
        var response = await client.DeleteAsync("/api/models/not-a-guid/dislike");

        // Assert
        response.StatusCode.ShouldBe(HttpStatusCode.BadRequest);
    }

    [Fact(DisplayName = "When removing a dislike from a missing model, the endpoint returns NotFound.")]
    public async Task RemoveDislike_MissingModel_ReturnsNotFound()
    {
        // Arrange
        await ResetStateAsync();
        var client = await AuthorizedClient();

        // Act
        var response = await client.DeleteAsync($"/api/models/{Guid.NewGuid()}/dislike");

        // Assert
        response.StatusCode.ShouldBe(HttpStatusCode.NotFound);
    }

    [Fact(DisplayName = "When the author removes a dislike from their own model, the endpoint returns Forbidden.")]
    public async Task RemoveDislike_Author_ReturnsForbidden()
    {
        // Arrange
        await ResetStateAsync();
        var owner = await UserFactory.CreateTestUser();
        var model = await ModelFactory.CreateTestModel(owner.Id);
        var client = await AuthorizedClient(owner.Email);

        // Act
        var response = await client.DeleteAsync($"/api/models/{model.Id}/dislike");

        // Assert
        response.StatusCode.ShouldBe(HttpStatusCode.Forbidden);
    }

    [Fact(DisplayName = "When the caller has no dislike, remove dislike returns Ok and the dislike count stays at zero.")]
    public async Task RemoveDislike_NoDislike_ReturnsOkAndLeavesCount()
    {
        // Arrange
        await ResetStateAsync();
        var owner = await UserFactory.CreateTestUser();
        var model = await ModelFactory.CreateTestModel(owner.Id);
        var client = await AuthorizedClient();

        // Act
        var response = await client.DeleteAsync($"/api/models/{model.Id}/dislike");

        // Assert
        response.StatusCode.ShouldBe(HttpStatusCode.OK);
        var stored = await DbContext.Models.AsNoTracking().FirstAsync(m => m.Id == model.Id);
        stored.Dislikes.ShouldBe(0);
    }

    private async Task<HttpClient> AuthorizedClient(string? email = null)
    {
        var client = Factory.CreateClient();
        var user = await UserFactory.CreateTestUser(email);
        var token = await GetAuthTokenWithClient(client, user.Email, "TestPassword123!");
        client.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue("Bearer", token);
        return client;
    }
}
