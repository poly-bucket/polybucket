using System.Net;
using Microsoft.EntityFrameworkCore;
using Shouldly;
using Xunit;

namespace PolyBucket.Api.Tests.Features.Collections.DeleteCollection;

[Collection("TestCollection")]
public class DeleteCollectionIntegrationTests : CollectionsIntegrationTest
{
    public DeleteCollectionIntegrationTests(TestCollectionFixture testFixture) : base(testFixture)
    {
    }

    [Fact(DisplayName = "When the caller is anonymous, DELETE /api/collections/{id} returns Unauthorized.")]
    public async Task Delete_Anonymous_ReturnsUnauthorized()
    {
        // Arrange
        await ResetStateAsync();
        using var client = Factory.CreateClient();

        // Act
        var response = await client.DeleteAsync($"/api/collections/{Guid.NewGuid()}");

        // Assert
        response.StatusCode.ShouldBe(HttpStatusCode.Unauthorized);
    }

    [Fact(DisplayName = "When another user deletes the collection, DELETE /api/collections/{id} returns Unauthorized and the row stays.")]
    public async Task Delete_OtherUser_ReturnsUnauthorized()
    {
        // Arrange
        await ResetStateAsync();
        var owner = await CreateTestUser("delete-owner@test.com", Password);
        var collection = await SeedCollectionAsync(owner.Id, "Kept");
        var (client, _) = await UserClient("delete-other@test.com");
        using var _ = client;

        // Act
        var response = await client.DeleteAsync($"/api/collections/{collection.Id}");

        // Assert
        response.StatusCode.ShouldBe(HttpStatusCode.Unauthorized);
        DbContext.ChangeTracker.Clear();
        (await DbContext.Collections.AsNoTracking().AnyAsync(item => item.Id == collection.Id)).ShouldBeTrue();
    }

    [Fact(DisplayName = "When the collection id is unknown, DELETE /api/collections/{id} returns NoContent.")]
    public async Task Delete_UnknownId_ReturnsNoContent()
    {
        // Arrange
        await ResetStateAsync();
        var (client, _) = await UserClient("delete-missing@test.com");
        using var _ = client;

        // Act
        var response = await client.DeleteAsync($"/api/collections/{Guid.NewGuid()}");

        // Assert
        response.StatusCode.ShouldBe(HttpStatusCode.NoContent);
    }

    [Fact(DisplayName = "When the owner deletes the collection, the collection and its model links are removed.")]
    public async Task Delete_Owner_RemovesCollectionAndLinks()
    {
        // Arrange
        await ResetStateAsync();
        var (client, user) = await UserClient("delete-owner-ok@test.com");
        using var _ = client;
        var collection = await SeedCollectionAsync(user.Id, "Gone");
        var model = await SeedModelAsync(user.Id);
        await SeedLinkAsync(collection.Id, model.Id);

        // Act
        var response = await client.DeleteAsync($"/api/collections/{collection.Id}");

        // Assert
        response.StatusCode.ShouldBe(HttpStatusCode.NoContent);
        DbContext.ChangeTracker.Clear();
        (await DbContext.Collections.AsNoTracking().AnyAsync(item => item.Id == collection.Id)).ShouldBeFalse();
        (await DbContext.CollectionModels.AsNoTracking().AnyAsync(item => item.CollectionId == collection.Id)).ShouldBeFalse();
        (await DbContext.Models.AsNoTracking().AnyAsync(item => item.Id == model.Id)).ShouldBeTrue();
    }
}
