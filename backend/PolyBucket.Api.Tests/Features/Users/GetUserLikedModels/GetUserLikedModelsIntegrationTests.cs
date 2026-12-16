using System.Linq;
using System.Net;
using System.Net.Http.Headers;
using System.Text.Json;
using System.Text.Json.Serialization;
using System.Threading.Tasks;
using PolyBucket.Api.Features.Users.GetUserLikedModels.Domain;
using PolyBucket.Database.Entities.Models;
using PolyBucket.Database.Entities.Models.Enums;
using Shouldly;
using Xunit;

namespace PolyBucket.Api.Tests.Features.Users.GetUserLikedModels;

[Collection("TestCollection")]
public class GetUserLikedModelsIntegrationTests : BaseIntegrationTest
{
    private static readonly JsonSerializerOptions JsonOptions = new()
    {
        PropertyNameCaseInsensitive = true,
        Converters = { new JsonStringEnumConverter() }
    };

    public GetUserLikedModelsIntegrationTests(TestCollectionFixture testFixture) : base(testFixture)
    {
    }

    [Fact(DisplayName = "When getting liked models for a user who liked a model, the liked models endpoint returns the model.")]
    public async Task GetUserLikedModels_AfterLike_ReturnsModel()
    {
        await ResetStateAsync();
        var client = Factory.CreateClient();
        var owner = await UserFactory.CreateTestUser("owner-liked-list@test.com");
        var liker = await UserFactory.CreateTestUser("liker-liked-list@test.com");
        var model = await ModelFactory.CreateTestModel(owner.Id);

        var token = await GetAuthTokenWithClient(client, liker.Email, "TestPassword123!");
        client.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue("Bearer", token);
        await client.PostAsync($"/api/models/{model.Id}/like", null);

        var response = await client.GetAsync($"/api/users/{liker.Id}/liked-models?page=1&pageSize=10");

        response.StatusCode.ShouldBe(HttpStatusCode.OK);
        var content = await response.Content.ReadAsStringAsync();
        var result = JsonSerializer.Deserialize<GetUserLikedModelsResult>(content, JsonOptions);

        result.ShouldNotBeNull();
        result!.Models.Count().ShouldBe(1);
        result.Models.First().Id.ShouldBe(model.Id);
    }

    [Fact(DisplayName = "When getting liked models by username, the profile liked models endpoint returns the model.")]
    public async Task GetUserLikedModelsByUsername_AfterLike_ReturnsModel()
    {
        await ResetStateAsync();
        var client = Factory.CreateClient();
        var owner = await UserFactory.CreateTestUser("owner-liked-username@test.com");
        var liker = await UserFactory.CreateTestUser("liker-liked-username@test.com");
        var model = await ModelFactory.CreateTestModel(owner.Id);

        var token = await GetAuthTokenWithClient(client, liker.Email, "TestPassword123!");
        client.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue("Bearer", token);
        await client.PostAsync($"/api/models/{model.Id}/like", null);

        var response = await client.GetAsync($"/api/users/profile/{liker.Username}/liked-models?page=1&pageSize=10");

        response.StatusCode.ShouldBe(HttpStatusCode.OK);
        var content = await response.Content.ReadAsStringAsync();
        var result = JsonSerializer.Deserialize<GetUserLikedModelsResult>(content, JsonOptions);

        result.ShouldNotBeNull();
        result!.Models.Count().ShouldBe(1);
        result.Models.First().Id.ShouldBe(model.Id);
    }

    [Fact(DisplayName = "When the liked models page size is 101, the API returns 400.")]
    public async Task GetUserLikedModels_InvalidPageSize_ReturnsBadRequest()
    {
        // Arrange
        await ResetStateAsync();
        var user = await UserFactory.CreateTestUser("liked-page@test.com");
        var client = Factory.CreateClient();

        // Act
        var response = await client.GetAsync($"/api/users/{user.Id}/liked-models?page=0&pageSize=101");

        // Assert
        response.StatusCode.ShouldBe(HttpStatusCode.BadRequest);
    }

    [Fact(DisplayName = "When the user has no likes, the liked models list is empty.")]
    public async Task GetUserLikedModels_Empty_ReturnsEmptyList()
    {
        // Arrange
        await ResetStateAsync();
        var user = await UserFactory.CreateTestUser("liked-empty@test.com");
        var client = Factory.CreateClient();

        // Act
        var response = await client.GetAsync($"/api/users/{user.Id}/liked-models");

        // Assert
        response.StatusCode.ShouldBe(HttpStatusCode.OK);
        var result = JsonSerializer.Deserialize<GetUserLikedModelsResult>(
            await response.Content.ReadAsStringAsync(),
            JsonOptions);
        result.ShouldNotBeNull();
        result!.Models.ShouldBeEmpty();
    }

    [Fact(DisplayName = "When a liked model is private, it is absent from the liked models list.")]
    public async Task GetUserLikedModels_PrivateModel_IsAbsent()
    {
        // Arrange
        await ResetStateAsync();
        var owner = await UserFactory.CreateTestUser("liked-private-owner@test.com");
        var liker = await UserFactory.CreateTestUser("liked-private-liker@test.com");
        var hidden = await ModelFactory.CreateTestModel(owner.Id);
        hidden.Privacy = PrivacySettings.Private;
        var visible = await ModelFactory.CreateTestModel(owner.Id);
        visible.Privacy = PrivacySettings.Public;
        DbContext.Likes.Add(new Like
        {
            Id = Guid.NewGuid(),
            ModelId = hidden.Id,
            UserId = liker.Id,
            Type = ModelReactionType.Like,
            CreatedAt = DateTime.UtcNow,
            CreatedById = liker.Id,
            UpdatedById = liker.Id
        });
        DbContext.Likes.Add(new Like
        {
            Id = Guid.NewGuid(),
            ModelId = visible.Id,
            UserId = liker.Id,
            Type = ModelReactionType.Like,
            CreatedAt = DateTime.UtcNow,
            CreatedById = liker.Id,
            UpdatedById = liker.Id
        });
        await DbContext.SaveChangesAsync();
        var client = Factory.CreateClient();

        // Act
        var response = await client.GetAsync($"/api/users/{liker.Id}/liked-models");

        // Assert
        var result = JsonSerializer.Deserialize<GetUserLikedModelsResult>(
            await response.Content.ReadAsStringAsync(),
            JsonOptions);
        result.ShouldNotBeNull();
        result!.Models.Select(model => model.Id).ShouldContain(visible.Id);
        result.Models.Select(model => model.Id).ShouldNotContain(hidden.Id);
    }
}
