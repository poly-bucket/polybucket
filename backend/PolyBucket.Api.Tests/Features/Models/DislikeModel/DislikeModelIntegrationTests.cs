using System.Net;
using System.Net.Http.Headers;
using System.Text.Json;
using Microsoft.EntityFrameworkCore;
using PolyBucket.Database.Entities.Models.Enums;
using Shouldly;
using Xunit;

namespace PolyBucket.Api.Tests.Features.Models.DislikeModel;

[Collection("TestCollection")]
public class DislikeModelIntegrationTests : BaseIntegrationTest
{
    public DislikeModelIntegrationTests(TestCollectionFixture testFixture) : base(testFixture)
    {
    }

    [Fact(DisplayName = "When disliking a model without authentication, the dislike endpoint returns Unauthorized.")]
    public async Task DislikeModel_Anonymous_ReturnsUnauthorized()
    {
        // Arrange
        await ResetStateAsync();
        var client = Factory.CreateClient();

        // Act
        var response = await client.PostAsync($"/api/models/{Guid.NewGuid()}/dislike", null);

        // Assert
        response.StatusCode.ShouldBe(HttpStatusCode.Unauthorized);
    }

    [Fact(DisplayName = "When the dislike route id is not a guid, the dislike endpoint returns BadRequest.")]
    public async Task DislikeModel_BadRouteId_ReturnsBadRequest()
    {
        // Arrange
        await ResetStateAsync();
        var client = await AuthorizedClient();

        // Act
        var response = await client.PostAsync("/api/models/not-a-guid/dislike", null);

        // Assert
        response.StatusCode.ShouldBe(HttpStatusCode.BadRequest);
    }

    [Fact(DisplayName = "When disliking a model that does not exist, the dislike endpoint returns NotFound.")]
    public async Task DislikeModel_MissingModel_ReturnsNotFound()
    {
        // Arrange
        await ResetStateAsync();
        var client = await AuthorizedClient();

        // Act
        var response = await client.PostAsync($"/api/models/{Guid.NewGuid()}/dislike", null);

        // Assert
        response.StatusCode.ShouldBe(HttpStatusCode.NotFound);
    }

    [Fact(DisplayName = "When the author dislikes their own model, the dislike endpoint returns Forbidden.")]
    public async Task DislikeModel_Author_ReturnsForbidden()
    {
        // Arrange
        await ResetStateAsync();
        var owner = await UserFactory.CreateTestUser();
        var model = await ModelFactory.CreateTestModel(owner.Id);
        var client = await AuthorizedClient(owner.Email);

        // Act
        var response = await client.PostAsync($"/api/models/{model.Id}/dislike", null);

        // Assert
        response.StatusCode.ShouldBe(HttpStatusCode.Forbidden);
    }

    [Fact(DisplayName = "When a stranger dislikes a private model, the dislike endpoint returns Unauthorized.")]
    public async Task DislikeModel_PrivateStranger_ReturnsUnauthorized()
    {
        // Arrange
        await ResetStateAsync();
        var owner = await UserFactory.CreateTestUser();
        var model = await ModelFactory.CreateTestModel(owner.Id);
        model.Privacy = PrivacySettings.Private;
        await DbContext.SaveChangesAsync();
        var client = await AuthorizedClient();

        // Act
        var response = await client.PostAsync($"/api/models/{model.Id}/dislike", null);

        // Assert
        response.StatusCode.ShouldBe(HttpStatusCode.Unauthorized);
    }

    [Fact(DisplayName = "When model likes are disabled, the dislike endpoint returns Forbidden.")]
    public async Task DislikeModel_ReactionsDisabled_ReturnsForbidden()
    {
        // Arrange
        await ResetStateAsync();
        var owner = await UserFactory.CreateTestUser();
        var model = await ModelFactory.CreateTestModel(owner.Id);
        var settings = await DbContext.ModelSettings.FirstAsync();
        settings.EnableModelLikes = false;
        await DbContext.SaveChangesAsync();
        var client = await AuthorizedClient();

        // Act
        var response = await client.PostAsync($"/api/models/{model.Id}/dislike", null);

        // Assert
        response.StatusCode.ShouldBe(HttpStatusCode.Forbidden);
    }

    [Fact(DisplayName = "When a caller dislikes a model, the dislike count becomes one.")]
    public async Task DislikeModel_FirstDislike_PersistsCount()
    {
        // Arrange
        await ResetStateAsync();
        var owner = await UserFactory.CreateTestUser();
        var model = await ModelFactory.CreateTestModel(owner.Id);
        var client = await AuthorizedClient();

        // Act
        var response = await client.PostAsync($"/api/models/{model.Id}/dislike", null);

        // Assert
        response.StatusCode.ShouldBe(HttpStatusCode.OK);
        using var doc = JsonDocument.Parse(await response.Content.ReadAsStringAsync());
        doc.RootElement.GetProperty("dislikes").GetInt32().ShouldBe(1);
        var stored = await DbContext.Models.AsNoTracking().FirstAsync(m => m.Id == model.Id);
        stored.Dislikes.ShouldBe(1);
    }

    [Fact(DisplayName = "When the caller dislikes a model twice, the dislike count stays at one.")]
    public async Task DislikeModel_SecondDislike_DoesNotIncreaseCount()
    {
        // Arrange
        await ResetStateAsync();
        var owner = await UserFactory.CreateTestUser();
        var model = await ModelFactory.CreateTestModel(owner.Id);
        var client = await AuthorizedClient();
        await client.PostAsync($"/api/models/{model.Id}/dislike", null);

        // Act
        var response = await client.PostAsync($"/api/models/{model.Id}/dislike", null);

        // Assert
        response.StatusCode.ShouldBe(HttpStatusCode.OK);
        var stored = await DbContext.Models.AsNoTracking().FirstAsync(m => m.Id == model.Id);
        stored.Dislikes.ShouldBe(1);
    }

    [Fact(DisplayName = "When a liked model is disliked, the like count moves to the dislike count.")]
    public async Task DislikeModel_AfterLike_MovesCounts()
    {
        // Arrange
        await ResetStateAsync();
        var owner = await UserFactory.CreateTestUser();
        var model = await ModelFactory.CreateTestModel(owner.Id);
        var client = await AuthorizedClient();
        await client.PostAsync($"/api/models/{model.Id}/like", null);

        // Act
        var response = await client.PostAsync($"/api/models/{model.Id}/dislike", null);

        // Assert
        response.StatusCode.ShouldBe(HttpStatusCode.OK);
        var stored = await DbContext.Models.AsNoTracking().FirstAsync(m => m.Id == model.Id);
        stored.Likes.ShouldBe(0);
        stored.Dislikes.ShouldBe(1);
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
