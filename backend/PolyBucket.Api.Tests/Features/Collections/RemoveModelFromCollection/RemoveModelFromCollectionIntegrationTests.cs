using System.Net;
using Microsoft.EntityFrameworkCore;
using Shouldly;
using Xunit;

namespace PolyBucket.Api.Tests.Features.Collections.RemoveModelFromCollection;

[Collection("TestCollection")]
public class RemoveModelFromCollectionIntegrationTests : CollectionsIntegrationTest
{
    public RemoveModelFromCollectionIntegrationTests(TestCollectionFixture testFixture) : base(testFixture)
    {
    }

    [Fact(DisplayName = "When the caller is anonymous, DELETE /api/collections/{collectionId}/models/{modelId} returns Unauthorized.")]
    public async Task Remove_Anonymous_ReturnsUnauthorized()
    {
        // Arrange
        await ResetStateAsync();
        using var client = Factory.CreateClient();

        // Act
        var response = await client.DeleteAsync($"/api/collections/{Guid.NewGuid()}/models/{Guid.NewGuid()}");

        // Assert
        response.StatusCode.ShouldBe(HttpStatusCode.Unauthorized);
    }

    [Fact(DisplayName = "When another user removes a model, DELETE /api/collections/{collectionId}/models/{modelId} returns Unauthorized.")]
    public async Task Remove_OtherUser_ReturnsUnauthorized()
    {
        // Arrange
        await ResetStateAsync();
        var owner = await CreateTestUser("remove-owner@test.com", Password);
        var collection = await SeedCollectionAsync(owner.Id, "Set");
        var model = await SeedModelAsync(owner.Id);
        await SeedLinkAsync(collection.Id, model.Id);
        var (client, _) = await UserClient("remove-other@test.com");
        using var _ = client;

        // Act
        var response = await client.DeleteAsync($"/api/collections/{collection.Id}/models/{model.Id}");

        // Assert
        response.StatusCode.ShouldBe(HttpStatusCode.Unauthorized);
        DbContext.ChangeTracker.Clear();
        (await DbContext.CollectionModels.CountAsync()).ShouldBe(1);
    }

    [Fact(DisplayName = "When the collection id is unknown, DELETE /api/collections/{collectionId}/models/{modelId} returns NotFound.")]
    public async Task Remove_UnknownCollection_ReturnsNotFound()
    {
        // Arrange
        await ResetStateAsync();
        var (client, user) = await UserClient("remove-missing@test.com");
        using var _ = client;
        var model = await SeedModelAsync(user.Id);

        // Act
        var response = await client.DeleteAsync($"/api/collections/{Guid.NewGuid()}/models/{model.Id}");

        // Assert
        response.StatusCode.ShouldBe(HttpStatusCode.NotFound);
    }

    [Fact(DisplayName = "When the model is not linked, DELETE /api/collections/{collectionId}/models/{modelId} returns BadRequest.")]
    public async Task Remove_NotLinked_ReturnsBadRequest()
    {
        // Arrange
        await ResetStateAsync();
        var (client, user) = await UserClient("remove-absent@test.com");
        using var _ = client;
        var collection = await SeedCollectionAsync(user.Id, "Set");
        var model = await SeedModelAsync(user.Id);

        // Act
        var response = await client.DeleteAsync($"/api/collections/{collection.Id}/models/{model.Id}");

        // Assert
        response.StatusCode.ShouldBe(HttpStatusCode.BadRequest);
    }

    [Fact(DisplayName = "When the model is linked, DELETE /api/collections/{collectionId}/models/{modelId} removes the link.")]
    public async Task Remove_Linked_ReturnsNoContent()
    {
        // Arrange
        await ResetStateAsync();
        var (client, user) = await UserClient("remove-linked@test.com");
        using var _ = client;
        var collection = await SeedCollectionAsync(user.Id, "Set");
        var model = await SeedModelAsync(user.Id);
        await SeedLinkAsync(collection.Id, model.Id);

        // Act
        var response = await client.DeleteAsync($"/api/collections/{collection.Id}/models/{model.Id}");

        // Assert
        response.StatusCode.ShouldBe(HttpStatusCode.NoContent);
        DbContext.ChangeTracker.Clear();
        (await DbContext.CollectionModels.CountAsync(item => item.CollectionId == collection.Id && item.ModelId == model.Id)).ShouldBe(0);
    }
}
