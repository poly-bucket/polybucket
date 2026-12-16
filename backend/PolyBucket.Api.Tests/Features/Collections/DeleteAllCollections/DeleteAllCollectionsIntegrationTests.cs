using System.Net;
using System.Net.Http.Json;
using Microsoft.EntityFrameworkCore;
using PolyBucket.Api.Features.Collections.DeleteAllCollections.Domain;
using Shouldly;
using Xunit;

namespace PolyBucket.Api.Tests.Features.Collections.DeleteAllCollections;

[Collection("TestCollection")]
public class DeleteAllCollectionsIntegrationTests : CollectionsIntegrationTest
{
    public DeleteAllCollectionsIntegrationTests(TestCollectionFixture testFixture) : base(testFixture)
    {
    }

    [Fact(DisplayName = "When the caller is anonymous, DELETE /api/admin/collections/delete-all returns Unauthorized.")]
    public async Task DeleteAll_Anonymous_ReturnsUnauthorized()
    {
        // Arrange
        await ResetStateAsync();
        using var client = Factory.CreateClient();

        // Act
        var response = await DeleteAllAsync(client, new { adminPassword = "secret" });

        // Assert
        response.StatusCode.ShouldBe(HttpStatusCode.Unauthorized);
    }

    [Fact(DisplayName = "When the caller lacks delete-any, DELETE /api/admin/collections/delete-all returns Forbidden.")]
    public async Task DeleteAll_User_ReturnsForbidden()
    {
        // Arrange
        await ResetStateAsync();
        var (client, _) = await UserClient("delete-all-user@test.com");
        using var _ = client;

        // Act
        var response = await DeleteAllAsync(client, new { adminPassword = "secret" });

        // Assert
        response.StatusCode.ShouldBe(HttpStatusCode.Forbidden);
    }

    [Fact(DisplayName = "When the extra role has delete-any and no collections exist, DELETE /api/admin/collections/delete-all returns a zero count.")]
    public async Task DeleteAll_ExtraRole_ReturnsZero()
    {
        // Arrange
        await ResetStateAsync();
        var (client, _) = await ClientWithDeleteAnyAsync("delete-all-extra@test.com");
        using var _ = client;

        // Act
        var response = await DeleteAllAsync(client, new { adminPassword = "secret" });

        // Assert
        response.StatusCode.ShouldBe(HttpStatusCode.OK);
        var body = await response.Content.ReadFromJsonAsync<DeleteAllCollectionsResponse>(JsonOptions);
        body!.Success.ShouldBeTrue();
        body.DeletedCount.ShouldBe(0);
    }

    [Fact(DisplayName = "When the password is missing or longer than 100 characters, DELETE /api/admin/collections/delete-all returns BadRequest.")]
    public async Task DeleteAll_InvalidPassword_ReturnsBadRequest()
    {
        // Arrange
        await ResetStateAsync();
        var (client, user) = await ClientWithDeleteAnyAsync("delete-all-bad@test.com");
        using var _ = client;
        var collection = await SeedCollectionAsync(user.Id, "Kept");

        // Act
        var missing = await DeleteAllAsync(client, new { });
        var longPassword = await DeleteAllAsync(client, new { adminPassword = new string('p', 101) });

        // Assert
        missing.StatusCode.ShouldBe(HttpStatusCode.BadRequest);
        longPassword.StatusCode.ShouldBe(HttpStatusCode.BadRequest);
        DbContext.ChangeTracker.Clear();
        (await DbContext.Collections.AsNoTracking().AnyAsync(item => item.Id == collection.Id)).ShouldBeTrue();
    }

    [Fact(DisplayName = "When the password is not the account password, DELETE /api/admin/collections/delete-all still deletes the rows.")]
    public async Task DeleteAll_WrongPassword_StillDeletes()
    {
        // Arrange
        await ResetStateAsync();
        var (client, user) = await ClientWithDeleteAnyAsync("delete-all-wrong@test.com");
        using var _ = client;
        await SeedCollectionAsync(user.Id, "Gone");

        // Act
        var response = await DeleteAllAsync(client, new { adminPassword = "not-the-account-password" });

        // Assert
        response.StatusCode.ShouldBe(HttpStatusCode.OK);
        var body = await response.Content.ReadFromJsonAsync<DeleteAllCollectionsResponse>(JsonOptions);
        body!.DeletedCount.ShouldBe(1);
        DbContext.ChangeTracker.Clear();
        (await DbContext.Collections.CountAsync()).ShouldBe(0);
    }

    [Fact(DisplayName = "When the password is a single space, DELETE /api/admin/collections/delete-all still deletes the rows.")]
    public async Task DeleteAll_WhitespacePassword_StillDeletes()
    {
        // Arrange
        await ResetStateAsync();
        var (client, user) = await ClientWithDeleteAnyAsync("delete-all-space@test.com");
        using var _ = client;
        await SeedCollectionAsync(user.Id, "Gone");

        // Act
        var response = await DeleteAllAsync(client, new { adminPassword = " " });

        // Assert
        response.StatusCode.ShouldBe(HttpStatusCode.OK);
        var body = await response.Content.ReadFromJsonAsync<DeleteAllCollectionsResponse>(JsonOptions);
        body!.DeletedCount.ShouldBe(1);
        DbContext.ChangeTracker.Clear();
        (await DbContext.Collections.CountAsync()).ShouldBe(0);
    }

    [Fact(DisplayName = "When delete-any succeeds, collections, links, and collection comments are removed.")]
    public async Task DeleteAll_Success_RemovesRows()
    {
        // Arrange
        await ResetStateAsync();
        var (client, user) = await ClientWithDeleteAnyAsync("delete-all-ok@test.com");
        using var _ = client;
        var first = await SeedCollectionAsync(user.Id, "One");
        await SeedCollectionAsync(user.Id, "Two");
        var model = await SeedModelAsync(user.Id);
        await SeedLinkAsync(first.Id, model.Id);
        await SeedCollectionCommentAsync(user.Id, first.Id);

        // Act
        var response = await DeleteAllAsync(client, new { adminPassword = "secret" });

        // Assert
        response.StatusCode.ShouldBe(HttpStatusCode.OK);
        var body = await response.Content.ReadFromJsonAsync<DeleteAllCollectionsResponse>(JsonOptions);
        body!.DeletedCount.ShouldBe(2);
        DbContext.ChangeTracker.Clear();
        (await DbContext.Collections.CountAsync()).ShouldBe(0);
        (await DbContext.CollectionModels.CountAsync()).ShouldBe(0);
        (await DbContext.EnhancedComments.CountAsync(item => item.TargetType == CommentTargetType.Collection)).ShouldBe(0);
    }
}
