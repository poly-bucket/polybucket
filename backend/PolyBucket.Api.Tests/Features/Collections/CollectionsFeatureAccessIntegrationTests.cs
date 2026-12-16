using System.Net;
using System.Net.Http.Json;
using Shouldly;
using Xunit;

namespace PolyBucket.Api.Tests.Features.Collections;

[Collection("TestCollection")]
public class CollectionsFeatureAccessIntegrationTests : CollectionsIntegrationTest
{
    public CollectionsFeatureAccessIntegrationTests(TestCollectionFixture testFixture) : base(testFixture)
    {
    }

    [Fact(DisplayName = "When collections are hidden, read returns Collections unavailable and write returns Collections disabled.")]
    public async Task Hidden_BlocksReadAndWrite()
    {
        // Arrange
        await ResetStateAsync();
        var (client, _) = await UserClient("gate-hidden@test.com");
        using var _ = client;
        await SetCollectionsAccessAsync(false, FeatureDisabledMode.Hidden);

        // Act
        var read = await client.GetAsync($"/api/collections/{Guid.NewGuid()}");
        var write = await client.PostAsJsonAsync("/api/collections", new { name = "Blocked" });

        // Assert
        read.StatusCode.ShouldBe(HttpStatusCode.Forbidden);
        (await read.Content.ReadAsStringAsync()).ShouldContain("Collections unavailable");
        write.StatusCode.ShouldBe(HttpStatusCode.Forbidden);
        (await write.Content.ReadAsStringAsync()).ShouldContain("Collections disabled");
    }

    [Fact(DisplayName = "When collections are read-only, a user can read and cannot create.")]
    public async Task ReadOnly_UserCanReadAndCannotWrite()
    {
        // Arrange
        await ResetStateAsync();
        var owner = await CreateTestUser("gate-read-owner@test.com", Password);
        var collection = await SeedCollectionAsync(owner.Id, "Open", CollectionVisibility.Public);
        var (client, _) = await UserClient("gate-read-user@test.com");
        using var _ = client;
        await SetCollectionsAccessAsync(false, FeatureDisabledMode.ReadOnly);

        // Act
        var read = await client.GetAsync($"/api/collections/{collection.Id}");
        var write = await client.PostAsJsonAsync("/api/collections", new { name = "Blocked" });

        // Assert
        read.StatusCode.ShouldBe(HttpStatusCode.OK);
        write.StatusCode.ShouldBe(HttpStatusCode.Forbidden);
        (await write.Content.ReadAsStringAsync()).ShouldContain("Collections disabled");
    }

    [Fact(DisplayName = "When collections are read-only, an admin can create a collection.")]
    public async Task ReadOnly_AdminCanWrite()
    {
        // Arrange
        await ResetStateAsync();
        var (client, _) = await AdminClient("gate-read-admin@test.com");
        using var _ = client;
        await SetCollectionsAccessAsync(false, FeatureDisabledMode.ReadOnly);

        // Act
        var response = await client.PostAsJsonAsync("/api/collections", new { name = "Allowed" });

        // Assert
        response.StatusCode.ShouldBe(HttpStatusCode.OK);
    }

    [Fact(DisplayName = "When collections are read-only, a non-admin with delete-any cannot delete all collections.")]
    public async Task ReadOnly_DeleteAnyUser_CannotDeleteAll()
    {
        // Arrange
        await ResetStateAsync();
        var (client, _) = await ClientWithDeleteAnyAsync("gate-read-delete@test.com");
        using var _ = client;
        await SetCollectionsAccessAsync(false, FeatureDisabledMode.ReadOnly);

        // Act
        var response = await DeleteAllAsync(client, new { adminPassword = "secret" });

        // Assert
        response.StatusCode.ShouldBe(HttpStatusCode.Forbidden);
        (await response.Content.ReadAsStringAsync()).ShouldContain("Collections disabled");
    }

    [Fact(DisplayName = "When collections are fully enabled, a user can create a collection.")]
    public async Task Full_UserCanWrite()
    {
        // Arrange
        await ResetStateAsync();
        var (client, _) = await UserClient("gate-full@test.com");
        using var _ = client;
        await SetCollectionsAccessAsync(true, FeatureDisabledMode.ReadOnly);

        // Act
        var response = await client.PostAsJsonAsync("/api/collections", new { name = "Allowed" });

        // Assert
        response.StatusCode.ShouldBe(HttpStatusCode.OK);
    }
}
