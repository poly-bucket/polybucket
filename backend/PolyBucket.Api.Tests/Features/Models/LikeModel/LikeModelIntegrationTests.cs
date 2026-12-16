using System;
using System.Linq;
using System.Net;
using System.Net.Http.Headers;
using System.Text.Json;
using System.Threading.Tasks;
using Microsoft.EntityFrameworkCore;
using Shouldly;
using Xunit;

namespace PolyBucket.Api.Tests.Features.Models.LikeModel;

[Collection("TestCollection")]
public class LikeModelIntegrationTests : BaseIntegrationTest
{
    public LikeModelIntegrationTests(TestCollectionFixture testFixture) : base(testFixture)
    {
    }

    [Fact(DisplayName = "When liking a model with a valid request, the like model endpoint returns Ok and persists the like.")]
    public async Task LikeModel_WithValidRequest_ReturnsOkAndPersistsLike()
    {
        await ResetStateAsync();
        var client = Factory.CreateClient();
        var owner = await UserFactory.CreateTestUser("owner-like@test.com");
        var liker = await UserFactory.CreateTestUser("liker-like@test.com");
        var model = await ModelFactory.CreateTestModel(owner.Id);

        var token = await GetAuthTokenWithClient(client, liker.Email, "TestPassword123!");
        client.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue("Bearer", token);

        var response = await client.PostAsync($"/api/models/{model.Id}/like", null);

        response.StatusCode.ShouldBe(HttpStatusCode.OK);
        using var doc = JsonDocument.Parse(await response.Content.ReadAsStringAsync());
        doc.RootElement.GetProperty("likes").GetInt32().ShouldBe(1);

        var updatedModel = await DbContext.Models.AsNoTracking().FirstAsync(m => m.Id == model.Id);
        updatedModel.Likes.ShouldBe(1);

        var like = await DbContext.Likes.AsNoTracking()
            .FirstOrDefaultAsync(l => l.ModelId == model.Id && l.UserId == liker.Id && l.DeletedAt == null);
        like.ShouldNotBeNull();
    }

    [Fact(DisplayName = "When liking a model without authentication, the like model endpoint returns Unauthorized.")]
    public async Task LikeModel_WithoutAuthentication_ReturnsUnauthorized()
    {
        await ResetStateAsync();
        var client = Factory.CreateClient();

        var response = await client.PostAsync($"/api/models/{Guid.NewGuid()}/like", null);

        response.StatusCode.ShouldBe(HttpStatusCode.Unauthorized);
    }

    [Fact(DisplayName = "When unliking a liked model, the unlike model endpoint returns Ok and decrements the counter.")]
    public async Task UnlikeModel_WithExistingLike_ReturnsOk()
    {
        await ResetStateAsync();
        var client = Factory.CreateClient();
        var owner = await UserFactory.CreateTestUser("owner-unlike@test.com");
        var liker = await UserFactory.CreateTestUser("liker-unlike@test.com");
        var model = await ModelFactory.CreateTestModel(owner.Id);

        var token = await GetAuthTokenWithClient(client, liker.Email, "TestPassword123!");
        client.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue("Bearer", token);

        await client.PostAsync($"/api/models/{model.Id}/like", null);

        var unlikeResponse = await client.DeleteAsync($"/api/models/{model.Id}/like");

        unlikeResponse.StatusCode.ShouldBe(HttpStatusCode.OK);

        var updatedModel = await DbContext.Models.AsNoTracking().FirstAsync(m => m.Id == model.Id);
        updatedModel.Likes.ShouldBe(0);
    }

    [Fact(DisplayName = "When liking a model that does not exist, the like model endpoint returns NotFound.")]
    public async Task LikeModel_WithNonExistentModel_ReturnsNotFound()
    {
        await ResetStateAsync();
        var client = Factory.CreateClient();
        var user = await UserFactory.CreateTestUser();

        var token = await GetAuthTokenWithClient(client, user.Email, "TestPassword123!");
        client.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue("Bearer", token);

        var response = await client.PostAsync($"/api/models/{Guid.NewGuid()}/like", null);

        response.StatusCode.ShouldBe(HttpStatusCode.NotFound);
    }

    [Fact(DisplayName = "When the like route id is not a guid, the like endpoint returns BadRequest.")]
    public async Task LikeModel_BadRouteId_ReturnsBadRequest()
    {
        // Arrange
        await ResetStateAsync();
        var client = Factory.CreateClient();
        var user = await UserFactory.CreateTestUser();
        var token = await GetAuthTokenWithClient(client, user.Email, "TestPassword123!");
        client.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue("Bearer", token);

        // Act
        var response = await client.PostAsync("/api/models/not-a-guid/like", null);

        // Assert
        response.StatusCode.ShouldBe(HttpStatusCode.BadRequest);
    }

    [Fact(DisplayName = "When the author likes their own model, the like endpoint returns Forbidden.")]
    public async Task LikeModel_Author_ReturnsForbidden()
    {
        // Arrange
        await ResetStateAsync();
        var client = Factory.CreateClient();
        var owner = await UserFactory.CreateTestUser();
        var model = await ModelFactory.CreateTestModel(owner.Id);
        var token = await GetAuthTokenWithClient(client, owner.Email, "TestPassword123!");
        client.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue("Bearer", token);

        // Act
        var response = await client.PostAsync($"/api/models/{model.Id}/like", null);

        // Assert
        response.StatusCode.ShouldBe(HttpStatusCode.Forbidden);
    }

    [Fact(DisplayName = "When a stranger likes a private model, the like endpoint returns Unauthorized.")]
    public async Task LikeModel_PrivateStranger_ReturnsUnauthorized()
    {
        // Arrange
        await ResetStateAsync();
        var client = Factory.CreateClient();
        var owner = await UserFactory.CreateTestUser();
        var stranger = await UserFactory.CreateTestUser();
        var model = await ModelFactory.CreateTestModel(owner.Id);
        model.Privacy = PolyBucket.Database.Entities.Models.Enums.PrivacySettings.Private;
        await DbContext.SaveChangesAsync();
        var token = await GetAuthTokenWithClient(client, stranger.Email, "TestPassword123!");
        client.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue("Bearer", token);

        // Act
        var response = await client.PostAsync($"/api/models/{model.Id}/like", null);

        // Assert
        response.StatusCode.ShouldBe(HttpStatusCode.Unauthorized);
    }

    [Fact(DisplayName = "When model likes are disabled, the like endpoint returns Forbidden.")]
    public async Task LikeModel_ReactionsDisabled_ReturnsForbidden()
    {
        // Arrange
        await ResetStateAsync();
        var client = Factory.CreateClient();
        var owner = await UserFactory.CreateTestUser();
        var liker = await UserFactory.CreateTestUser();
        var model = await ModelFactory.CreateTestModel(owner.Id);
        var settings = await DbContext.ModelSettings.FirstAsync();
        settings.EnableModelLikes = false;
        await DbContext.SaveChangesAsync();
        var token = await GetAuthTokenWithClient(client, liker.Email, "TestPassword123!");
        client.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue("Bearer", token);

        // Act
        var response = await client.PostAsync($"/api/models/{model.Id}/like", null);

        // Assert
        response.StatusCode.ShouldBe(HttpStatusCode.Forbidden);
    }
}
