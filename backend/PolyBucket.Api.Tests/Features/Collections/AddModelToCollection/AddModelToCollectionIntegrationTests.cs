using System.Net;
using Microsoft.EntityFrameworkCore;
using PolyBucket.Api.Features.Authentication.Authorization;
using Shouldly;
using Xunit;

namespace PolyBucket.Api.Tests.Features.Collections.AddModelToCollection;

[Collection("TestCollection")]
public class AddModelToCollectionIntegrationTests : CollectionsIntegrationTest
{
    public AddModelToCollectionIntegrationTests(TestCollectionFixture testFixture) : base(testFixture)
    {
    }

    [Fact(DisplayName = "When the caller is anonymous, POST /api/collections/{collectionId}/models/{modelId} returns Unauthorized.")]
    public async Task Add_Anonymous_ReturnsUnauthorized()
    {
        // Arrange
        await ResetStateAsync();
        using var client = Factory.CreateClient();

        // Act
        var response = await client.PostAsync($"/api/collections/{Guid.NewGuid()}/models/{Guid.NewGuid()}", null);

        // Assert
        response.StatusCode.ShouldBe(HttpStatusCode.Unauthorized);
    }

    [Fact(DisplayName = "When another user adds a model, POST /api/collections/{collectionId}/models/{modelId} returns Unauthorized.")]
    public async Task Add_OtherUser_ReturnsUnauthorized()
    {
        // Arrange
        await ResetStateAsync();
        var owner = await CreateTestUser("add-owner@test.com", Password);
        var collection = await SeedCollectionAsync(owner.Id, "Set");
        var model = await SeedModelAsync(owner.Id);
        var (client, _) = await UserClient("add-other@test.com");
        using var _ = client;

        // Act
        var response = await client.PostAsync($"/api/collections/{collection.Id}/models/{model.Id}", null);

        // Assert
        response.StatusCode.ShouldBe(HttpStatusCode.Unauthorized);
        DbContext.ChangeTracker.Clear();
        (await DbContext.CollectionModels.CountAsync()).ShouldBe(0);
    }

    [Fact(DisplayName = "When the collection id is unknown, POST /api/collections/{collectionId}/models/{modelId} returns NotFound.")]
    public async Task Add_UnknownCollection_ReturnsNotFound()
    {
        // Arrange
        await ResetStateAsync();
        var (client, user) = await UserClient("add-missing-col@test.com");
        using var _ = client;
        var model = await SeedModelAsync(user.Id);

        // Act
        var response = await client.PostAsync($"/api/collections/{Guid.NewGuid()}/models/{model.Id}", null);

        // Assert
        response.StatusCode.ShouldBe(HttpStatusCode.NotFound);
    }

    [Fact(DisplayName = "When the model id is unknown, POST /api/collections/{collectionId}/models/{modelId} returns NotFound.")]
    public async Task Add_UnknownModel_ReturnsNotFound()
    {
        // Arrange
        await ResetStateAsync();
        var (client, user) = await UserClient("add-missing-model@test.com");
        using var _ = client;
        var collection = await SeedCollectionAsync(user.Id, "Set");

        // Act
        var response = await client.PostAsync($"/api/collections/{collection.Id}/models/{Guid.NewGuid()}", null);

        // Assert
        response.StatusCode.ShouldBe(HttpStatusCode.NotFound);
    }

    [Fact(DisplayName = "When the model is soft-deleted, POST /api/collections/{collectionId}/models/{modelId} returns NotFound.")]
    public async Task Add_SoftDeletedModel_ReturnsNotFound()
    {
        // Arrange
        await ResetStateAsync();
        var (client, user) = await UserClient("add-deleted@test.com");
        using var _ = client;
        var collection = await SeedCollectionAsync(user.Id, "Set");
        var model = await SeedModelAsync(user.Id, DateTime.UtcNow);

        // Act
        var response = await client.PostAsync($"/api/collections/{collection.Id}/models/{model.Id}", null);

        // Assert
        response.StatusCode.ShouldBe(HttpStatusCode.NotFound);
        DbContext.ChangeTracker.Clear();
        (await DbContext.CollectionModels.CountAsync(item => item.CollectionId == collection.Id && item.ModelId == model.Id)).ShouldBe(0);
    }

    [Fact(DisplayName = "When another user's private model is added, POST returns NotFound.")]
    public async Task Add_OtherUsersPrivateModel_ReturnsNotFound()
    {
        // Arrange
        await ResetStateAsync();
        var other = await CreateTestUser("add-private-other@test.com", Password);
        var privateModel = await SeedModelAsync(other.Id, name: "Secret part");
        privateModel.Privacy = PrivacySettings.Private;
        await DbContext.SaveChangesAsync();
        var (client, owner) = await UserClient("add-private-owner@test.com");
        using var _ = client;
        var collection = await SeedCollectionAsync(owner.Id, "Set");

        // Act
        var response = await client.PostAsync($"/api/collections/{collection.Id}/models/{privateModel.Id}", null);

        // Assert
        response.StatusCode.ShouldBe(HttpStatusCode.NotFound);
        DbContext.ChangeTracker.Clear();
        (await DbContext.CollectionModels.CountAsync()).ShouldBe(0);
    }

    [Fact(DisplayName = "When the owner adds their own private model, POST returns NoContent.")]
    public async Task Add_OwnPrivateModel_ReturnsNoContent()
    {
        // Arrange
        await ResetStateAsync();
        var (client, user) = await UserClient("add-own-private@test.com");
        using var _ = client;
        var collection = await SeedCollectionAsync(user.Id, "Set");
        var model = await SeedModelAsync(user.Id, name: "My secret");
        model.Privacy = PrivacySettings.Private;
        await DbContext.SaveChangesAsync();

        // Act
        var response = await client.PostAsync($"/api/collections/{collection.Id}/models/{model.Id}", null);

        // Assert
        response.StatusCode.ShouldBe(HttpStatusCode.NoContent);
    }

    [Fact(DisplayName = "When a model is added twice, the first call returns NoContent and the second returns BadRequest.")]
    public async Task Add_SecondTime_ReturnsBadRequest()
    {
        // Arrange
        await ResetStateAsync();
        var (client, user) = await UserClient("add-twice@test.com");
        using var _ = client;
        var collection = await SeedCollectionAsync(user.Id, "Set");
        var model = await SeedModelAsync(user.Id);
        var url = $"/api/collections/{collection.Id}/models/{model.Id}";

        // Act
        var first = await client.PostAsync(url, null);
        var second = await client.PostAsync(url, null);

        // Assert
        first.StatusCode.ShouldBe(HttpStatusCode.NoContent);
        second.StatusCode.ShouldBe(HttpStatusCode.BadRequest);
        DbContext.ChangeTracker.Clear();
        (await DbContext.CollectionModels.CountAsync(item => item.CollectionId == collection.Id && item.ModelId == model.Id)).ShouldBe(1);
    }

    [Fact(DisplayName = "When verification is required and the user is unverified, POST /api/collections/{collectionId}/models/{modelId} returns Forbidden.")]
    public async Task Add_Unverified_ReturnsForbidden()
    {
        // Arrange
        await ResetStateAsync();
        var (token, user) = await RegisterUnverifiedAsync("addunv@polybucket.test");
        var collection = await SeedCollectionAsync(user.Id, "Set");
        var model = await SeedModelAsync(user.Id);
        using var client = ClientWithToken(token);

        // Act
        var response = await client.PostAsync($"/api/collections/{collection.Id}/models/{model.Id}", null);

        // Assert
        response.StatusCode.ShouldBe(HttpStatusCode.Forbidden);
        (await response.Content.ReadAsStringAsync()).ShouldContain(RequireVerifiedEmailAttribute.ErrorCode);
        DbContext.ChangeTracker.Clear();
        (await DbContext.CollectionModels.CountAsync()).ShouldBe(0);
    }
}
