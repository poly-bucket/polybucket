using System.Net;
using System.Net.Http.Headers;
using Microsoft.EntityFrameworkCore;
using Shouldly;
using Xunit;

namespace PolyBucket.Api.Tests.Features.Models.UnlikeModel;

[Collection("TestCollection")]
public class UnlikeModelIntegrationTests : BaseIntegrationTest
{
    public UnlikeModelIntegrationTests(TestCollectionFixture testFixture) : base(testFixture)
    {
    }

    [Fact(DisplayName = "When unliking a model without authentication, the unlike endpoint returns Unauthorized.")]
    public async Task UnlikeModel_Anonymous_ReturnsUnauthorized()
    {
        // Arrange
        await ResetStateAsync();
        var client = Factory.CreateClient();

        // Act
        var response = await client.DeleteAsync($"/api/models/{Guid.NewGuid()}/like");

        // Assert
        response.StatusCode.ShouldBe(HttpStatusCode.Unauthorized);
    }

    [Fact(DisplayName = "When the unlike route id is not a guid, the unlike endpoint returns BadRequest.")]
    public async Task UnlikeModel_BadRouteId_ReturnsBadRequest()
    {
        // Arrange
        await ResetStateAsync();
        var client = await AuthorizedClient();

        // Act
        var response = await client.DeleteAsync("/api/models/not-a-guid/like");

        // Assert
        response.StatusCode.ShouldBe(HttpStatusCode.BadRequest);
    }

    [Fact(DisplayName = "When unliking a model that does not exist, the unlike endpoint returns NotFound.")]
    public async Task UnlikeModel_MissingModel_ReturnsNotFound()
    {
        // Arrange
        await ResetStateAsync();
        var client = await AuthorizedClient();

        // Act
        var response = await client.DeleteAsync($"/api/models/{Guid.NewGuid()}/like");

        // Assert
        response.StatusCode.ShouldBe(HttpStatusCode.NotFound);
    }

    [Fact(DisplayName = "When the author unlikes their own model, the unlike endpoint returns Forbidden.")]
    public async Task UnlikeModel_Author_ReturnsForbidden()
    {
        // Arrange
        await ResetStateAsync();
        var owner = await UserFactory.CreateTestUser();
        var model = await ModelFactory.CreateTestModel(owner.Id);
        var client = await AuthorizedClient(owner.Email);

        // Act
        var response = await client.DeleteAsync($"/api/models/{model.Id}/like");

        // Assert
        response.StatusCode.ShouldBe(HttpStatusCode.Forbidden);
    }

    [Fact(DisplayName = "When the caller has no like, unlike returns Ok and the like count stays at zero.")]
    public async Task UnlikeModel_NoLike_ReturnsOkAndLeavesCount()
    {
        // Arrange
        await ResetStateAsync();
        var owner = await UserFactory.CreateTestUser();
        var model = await ModelFactory.CreateTestModel(owner.Id);
        var client = await AuthorizedClient();

        // Act
        var response = await client.DeleteAsync($"/api/models/{model.Id}/like");

        // Assert
        response.StatusCode.ShouldBe(HttpStatusCode.OK);
        var stored = await DbContext.Models.AsNoTracking().FirstAsync(m => m.Id == model.Id);
        stored.Likes.ShouldBe(0);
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
