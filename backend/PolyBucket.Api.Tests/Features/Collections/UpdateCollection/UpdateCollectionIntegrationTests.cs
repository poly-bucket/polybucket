using System.Net;
using System.Net.Http.Json;
using Microsoft.EntityFrameworkCore;
using PolyBucket.Api.Features.Authentication.Authorization;
using Shouldly;
using Xunit;

namespace PolyBucket.Api.Tests.Features.Collections.UpdateCollection;

[Collection("TestCollection")]
public class UpdateCollectionIntegrationTests : CollectionsIntegrationTest
{
    public UpdateCollectionIntegrationTests(TestCollectionFixture testFixture) : base(testFixture)
    {
    }

    [Fact(DisplayName = "When the caller is anonymous, PUT /api/collections/{id} returns Unauthorized.")]
    public async Task Update_Anonymous_ReturnsUnauthorized()
    {
        // Arrange
        await ResetStateAsync();
        using var client = Factory.CreateClient();
        var id = Guid.NewGuid();

        // Act
        var response = await client.PutAsJsonAsync($"/api/collections/{id}", new { id });

        // Assert
        response.StatusCode.ShouldBe(HttpStatusCode.Unauthorized);
    }

    [Fact(DisplayName = "When the route id and the body id differ, PUT /api/collections/{id} returns BadRequest.")]
    public async Task Update_IdMismatch_ReturnsBadRequest()
    {
        // Arrange
        await ResetStateAsync();
        var (client, _) = await UserClient("update-mismatch@test.com");
        using var _ = client;

        // Act
        var response = await client.PutAsJsonAsync($"/api/collections/{Guid.NewGuid()}", new { id = Guid.NewGuid(), name = "Nope" });

        // Assert
        response.StatusCode.ShouldBe(HttpStatusCode.BadRequest);
    }

    [Fact(DisplayName = "When the name is shorter than 3 characters, PUT /api/collections/{id} returns BadRequest.")]
    public async Task Update_ShortName_ReturnsBadRequest()
    {
        // Arrange
        await ResetStateAsync();
        var (client, user) = await UserClient("update-short@test.com");
        using var _ = client;
        var collection = await SeedCollectionAsync(user.Id, "Original");

        // Act
        var response = await client.PutAsJsonAsync($"/api/collections/{collection.Id}", new { id = collection.Id, name = "ab" });

        // Assert
        response.StatusCode.ShouldBe(HttpStatusCode.BadRequest);
        DbContext.ChangeTracker.Clear();
        (await DbContext.Collections.AsNoTracking().SingleAsync(item => item.Id == collection.Id)).Name.ShouldBe("Original");
    }

    [Fact(DisplayName = "When the name is omitted, PUT /api/collections/{id} keeps the stored name.")]
    public async Task Update_OmittedName_KeepsName()
    {
        // Arrange
        await ResetStateAsync();
        var (client, user) = await UserClient("update-keep@test.com");
        using var _ = client;
        var collection = await SeedCollectionAsync(user.Id, "Original", description: "Desc");

        // Act
        var response = await client.PutAsJsonAsync($"/api/collections/{collection.Id}", new { id = collection.Id });

        // Assert
        response.StatusCode.ShouldBe(HttpStatusCode.OK);
        DbContext.ChangeTracker.Clear();
        var row = await DbContext.Collections.AsNoTracking().SingleAsync(item => item.Id == collection.Id);
        row.Name.ShouldBe("Original");
        row.Description.ShouldBe("Desc");
    }

    [Fact(DisplayName = "When another user updates the collection, PUT /api/collections/{id} returns Unauthorized and the row stays.")]
    public async Task Update_OtherUser_ReturnsUnauthorized()
    {
        // Arrange
        await ResetStateAsync();
        var owner = await CreateTestUser("update-owner@test.com", Password);
        var collection = await SeedCollectionAsync(owner.Id, "Original");
        var (client, _) = await UserClient("update-other@test.com");
        using var _ = client;

        // Act
        var response = await client.PutAsJsonAsync($"/api/collections/{collection.Id}", new { id = collection.Id, name = "Stolen" });

        // Assert
        response.StatusCode.ShouldBe(HttpStatusCode.Unauthorized);
        DbContext.ChangeTracker.Clear();
        (await DbContext.Collections.AsNoTracking().SingleAsync(item => item.Id == collection.Id)).Name.ShouldBe("Original");
    }

    [Fact(DisplayName = "When the collection id is unknown, PUT /api/collections/{id} returns NotFound.")]
    public async Task Update_UnknownId_ReturnsNotFound()
    {
        // Arrange
        await ResetStateAsync();
        var (client, _) = await UserClient("update-missing@test.com");
        using var _ = client;
        var id = Guid.NewGuid();

        // Act
        var response = await client.PutAsJsonAsync($"/api/collections/{id}", new { id, name = "Missing" });

        // Assert
        response.StatusCode.ShouldBe(HttpStatusCode.NotFound);
    }

    [Fact(DisplayName = "When visibility becomes public, PUT /api/collections/{id} clears the password hash.")]
    public async Task Update_Public_ClearsHash()
    {
        // Arrange
        await ResetStateAsync();
        var (client, user) = await UserClient("update-public@test.com");
        using var _ = client;
        var collection = await SeedCollectionAsync(user.Id, "Locked", CollectionVisibility.Unlisted, "old-hash");

        // Act
        var response = await client.PutAsJsonAsync($"/api/collections/{collection.Id}", new { id = collection.Id, visibility = "Public" });

        // Assert
        response.StatusCode.ShouldBe(HttpStatusCode.OK);
        DbContext.ChangeTracker.Clear();
        (await DbContext.Collections.AsNoTracking().SingleAsync(item => item.Id == collection.Id)).PasswordHash.ShouldBeNull();
    }

    [Fact(DisplayName = "When visibility becomes unlisted without a password, PUT /api/collections/{id} clears the password hash.")]
    public async Task Update_UnlistedWithoutPassword_ClearsHash()
    {
        // Arrange
        await ResetStateAsync();
        var (client, user) = await UserClient("update-clear@test.com");
        using var _ = client;
        var collection = await SeedCollectionAsync(user.Id, "Locked", CollectionVisibility.Private, "old-hash");

        // Act
        var response = await client.PutAsJsonAsync($"/api/collections/{collection.Id}", new { id = collection.Id, visibility = "Unlisted" });

        // Assert
        response.StatusCode.ShouldBe(HttpStatusCode.OK);
        DbContext.ChangeTracker.Clear();
        (await DbContext.Collections.AsNoTracking().SingleAsync(item => item.Id == collection.Id)).PasswordHash.ShouldBeNull();
    }

    [Fact(DisplayName = "When a new unlisted password is sent, PUT /api/collections/{id} replaces the hash.")]
    public async Task Update_NewPassword_ReplacesHash()
    {
        // Arrange
        await ResetStateAsync();
        var (client, user) = await UserClient("update-hash@test.com");
        using var _ = client;
        var collection = await SeedCollectionAsync(user.Id, "Locked", CollectionVisibility.Unlisted, "old-hash");

        // Act
        var response = await client.PutAsJsonAsync(
            $"/api/collections/{collection.Id}",
            new { id = collection.Id, visibility = "Unlisted", password = "replacement1" });

        // Assert
        response.StatusCode.ShouldBe(HttpStatusCode.OK);
        DbContext.ChangeTracker.Clear();
        var row = await DbContext.Collections.AsNoTracking().SingleAsync(item => item.Id == collection.Id);
        row.PasswordHash.ShouldNotBeNull();
        row.PasswordHash.ShouldNotBe("old-hash");
        row.PasswordHash.ShouldNotBe("replacement1");
    }

    [Fact(DisplayName = "When verification is required and the user is unverified, PUT /api/collections/{id} returns Forbidden.")]
    public async Task Update_Unverified_ReturnsForbidden()
    {
        // Arrange
        await ResetStateAsync();
        var (token, user) = await RegisterUnverifiedAsync("updunv@polybucket.test");
        var collection = await SeedCollectionAsync(user.Id, "Original");
        using var client = ClientWithToken(token);

        // Act
        var response = await client.PutAsJsonAsync($"/api/collections/{collection.Id}", new { id = collection.Id, name = "Changed" });

        // Assert
        response.StatusCode.ShouldBe(HttpStatusCode.Forbidden);
        (await response.Content.ReadAsStringAsync()).ShouldContain(RequireVerifiedEmailAttribute.ErrorCode);
        DbContext.ChangeTracker.Clear();
        (await DbContext.Collections.AsNoTracking().SingleAsync(item => item.Id == collection.Id)).Name.ShouldBe("Original");
    }
}
