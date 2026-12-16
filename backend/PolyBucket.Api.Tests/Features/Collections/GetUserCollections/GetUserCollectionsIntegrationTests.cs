using System.Net;
using System.Net.Http.Json;
using Microsoft.EntityFrameworkCore;
using PolyBucket.Api.Features.Collections.GetUserCollections.Http;
using Shouldly;
using Xunit;

namespace PolyBucket.Api.Tests.Features.Collections.GetUserCollections;

[Collection("TestCollection")]
public class GetUserCollectionsIntegrationTests : CollectionsIntegrationTest
{
    public GetUserCollectionsIntegrationTests(TestCollectionFixture testFixture) : base(testFixture)
    {
    }

    [Fact(DisplayName = "When the caller is anonymous, GET /api/collections/mine returns Unauthorized.")]
    public async Task Mine_Anonymous_ReturnsUnauthorized()
    {
        // Arrange
        await ResetStateAsync();
        using var client = Factory.CreateClient();

        // Act
        var response = await client.GetAsync("/api/collections/mine");

        // Assert
        response.StatusCode.ShouldBe(HttpStatusCode.Unauthorized);
    }

    [Fact(DisplayName = "When page is 0 and pageSize is 0 or 101, GET /api/collections/mine uses page 1 and page size 12.")]
    public async Task Mine_InvalidPaging_Clamps()
    {
        // Arrange
        await ResetStateAsync();
        var (client, user) = await UserClient("mine-page@test.com");
        using var _ = client;
        await SeedCollectionAsync(user.Id, "Only", CollectionVisibility.Private);

        // Act
        var zero = await client.GetAsync("/api/collections/mine?page=0&pageSize=0");
        var large = await client.GetAsync("/api/collections/mine?page=2&pageSize=101");

        // Assert
        zero.StatusCode.ShouldBe(HttpStatusCode.OK);
        large.StatusCode.ShouldBe(HttpStatusCode.OK);
        var zeroBody = await zero.Content.ReadFromJsonAsync<GetUserCollectionsResponseDto>(JsonOptions);
        var largeBody = await large.Content.ReadFromJsonAsync<GetUserCollectionsResponseDto>(JsonOptions);
        zeroBody!.Page.ShouldBe(1);
        zeroBody.PageSize.ShouldBe(12);
        largeBody!.Page.ShouldBe(2);
        largeBody.PageSize.ShouldBe(12);
    }

    [Fact(DisplayName = "When the owner lists collections, private and unlisted rows are included and a soft-deleted row is omitted.")]
    public async Task Mine_Owner_IncludesHiddenAndOmitsDeleted()
    {
        // Arrange
        await ResetStateAsync();
        var (client, user) = await UserClient("mine-rows@test.com");
        using var _ = client;
        await SeedCollectionAsync(user.Id, "Private Set", CollectionVisibility.Private);
        await SeedCollectionAsync(user.Id, "Unlisted Set", CollectionVisibility.Unlisted);
        await SeedCollectionAsync(user.Id, "Deleted Set", CollectionVisibility.Public, deletedAt: DateTime.UtcNow);

        // Act
        var response = await client.GetAsync("/api/collections/mine");

        // Assert
        response.StatusCode.ShouldBe(HttpStatusCode.OK);
        var names = (await response.Content.ReadFromJsonAsync<GetUserCollectionsResponseDto>(JsonOptions))!.Collections
            .Select(item => item.Name)
            .OrderBy(name => name)
            .ToList();
        names.ShouldBe(["Private Set", "Unlisted Set"]);
    }

    [Fact(DisplayName = "When the search text matches a name, GET /api/collections/mine returns that row only.")]
    public async Task Mine_Search_ReturnsMatch()
    {
        // Arrange
        await ResetStateAsync();
        var (client, user) = await UserClient("mine-search@test.com");
        using var _ = client;
        await SeedCollectionAsync(user.Id, "Alpha Prints", CollectionVisibility.Private);
        await SeedCollectionAsync(user.Id, "Beta Tools", CollectionVisibility.Private);

        // Act
        var response = await client.GetAsync("/api/collections/mine?searchQuery=Alpha");

        // Assert
        response.StatusCode.ShouldBe(HttpStatusCode.OK);
        var names = (await response.Content.ReadFromJsonAsync<GetUserCollectionsResponseDto>(JsonOptions))!.Collections
            .Select(item => item.Name)
            .ToList();
        names.ShouldBe(["Alpha Prints"]);
    }

    [Fact(DisplayName = "When the search text is whitespace, GET /api/collections/mine returns every visible row.")]
    public async Task Mine_WhitespaceSearch_ReturnsAll()
    {
        // Arrange
        await ResetStateAsync();
        var (client, user) = await UserClient("mine-blank@test.com");
        using var _ = client;
        await SeedCollectionAsync(user.Id, "Alpha Prints", CollectionVisibility.Private);
        await SeedCollectionAsync(user.Id, "Beta Tools", CollectionVisibility.Private);

        // Act
        var response = await client.GetAsync($"/api/collections/mine?searchQuery={Uri.EscapeDataString("   ")}");

        // Assert
        response.StatusCode.ShouldBe(HttpStatusCode.OK);
        var names = (await response.Content.ReadFromJsonAsync<GetUserCollectionsResponseDto>(JsonOptions))!.Collections
            .Select(item => item.Name)
            .OrderBy(name => name)
            .ToList();
        names.ShouldBe(["Alpha Prints", "Beta Tools"]);
    }

    [Fact(DisplayName = "When the page is past the end, GET /api/collections/mine returns an empty list and the same total count.")]
    public async Task Mine_PagePastEnd_IsEmpty()
    {
        // Arrange
        await ResetStateAsync();
        var (client, user) = await UserClient("mine-end@test.com");
        using var _ = client;
        await SeedCollectionAsync(user.Id, "Only", CollectionVisibility.Private);

        // Act
        var response = await client.GetAsync("/api/collections/mine?page=2&pageSize=12");

        // Assert
        response.StatusCode.ShouldBe(HttpStatusCode.OK);
        var body = await response.Content.ReadFromJsonAsync<GetUserCollectionsResponseDto>(JsonOptions);
        body!.Collections.ShouldBeEmpty();
        body.TotalCount.ShouldBe(1);
    }

    [Fact(DisplayName = "When an anonymous caller lists a profile, only the public collection is returned and the hash is omitted.")]
    public async Task Profile_Anonymous_ShowsPublicOnly()
    {
        // Arrange
        await ResetStateAsync();
        var owner = await CreateTestUser("profile-owner@test.com", Password);
        await SeedCollectionAsync(owner.Id, "Public Set", CollectionVisibility.Public, "stored-hash-value");
        await SeedCollectionAsync(owner.Id, "Private Set", CollectionVisibility.Private);
        await SeedCollectionAsync(owner.Id, "Unlisted Set", CollectionVisibility.Unlisted);
        using var client = Factory.CreateClient();

        // Act
        var response = await client.GetAsync($"/api/collections/user/{owner.Id}");

        // Assert
        response.StatusCode.ShouldBe(HttpStatusCode.OK);
        var raw = await response.Content.ReadAsStringAsync();
        raw.ShouldNotContain("passwordHash");
        raw.ShouldNotContain("stored-hash-value");
        var body = System.Text.Json.JsonSerializer.Deserialize<GetUserCollectionsResponseDto>(raw, JsonOptions);
        body!.Collections.Select(item => item.Name).ShouldBe(["Public Set"]);
        body.Collections[0].IsPasswordProtected.ShouldBeTrue();
    }

    [Fact(DisplayName = "When a stranger requests a private profile, GET /api/collections/user/{userId} returns Forbidden.")]
    public async Task Profile_Private_ReturnsForbidden()
    {
        // Arrange
        await ResetStateAsync();
        var owner = await CreateTestUser("profile-private@test.com", Password);
        owner.IsProfilePublic = false;
        await DbContext.SaveChangesAsync();
        var (client, _) = await UserClient("profile-stranger@test.com");
        using var _ = client;

        // Act
        var response = await client.GetAsync($"/api/collections/user/{owner.Id}");

        // Assert
        response.StatusCode.ShouldBe(HttpStatusCode.Forbidden);
        (await response.Content.ReadAsStringAsync()).ShouldContain("User profile is private");
    }

    [Fact(DisplayName = "When the user id is unknown, GET /api/collections/user/{userId} returns NotFound.")]
    public async Task Profile_UnknownUser_ReturnsNotFound()
    {
        // Arrange
        await ResetStateAsync();
        using var client = Factory.CreateClient();

        // Act
        var response = await client.GetAsync($"/api/collections/user/{Guid.NewGuid()}");

        // Assert
        response.StatusCode.ShouldBe(HttpStatusCode.NotFound);
    }

    [Fact(DisplayName = "When the user id is not a guid, GET /api/collections/user/{userId} returns BadRequest.")]
    public async Task Profile_NonGuid_ReturnsBadRequest()
    {
        // Arrange
        await ResetStateAsync();
        using var client = Factory.CreateClient();

        // Act
        var response = await client.GetAsync("/api/collections/user/not-a-guid");

        // Assert
        response.StatusCode.ShouldBe(HttpStatusCode.BadRequest);
    }

    [Fact(DisplayName = "When the owner or an admin lists a profile, the private collection is included.")]
    public async Task Profile_OwnerAndAdmin_SeePrivate()
    {
        // Arrange
        await ResetStateAsync();
        var (ownerClient, owner) = await UserClient("profile-self@test.com");
        using var ownerHold = ownerClient;
        await SeedCollectionAsync(owner.Id, "Private Set", CollectionVisibility.Private);
        var (adminClient, _) = await AdminClient("profile-admin@test.com");
        using var adminHold = adminClient;

        // Act
        var asOwner = await ownerClient.GetAsync($"/api/collections/user/{owner.Id}");
        var asAdmin = await adminClient.GetAsync($"/api/collections/user/{owner.Id}");

        // Assert
        asOwner.StatusCode.ShouldBe(HttpStatusCode.OK);
        asAdmin.StatusCode.ShouldBe(HttpStatusCode.OK);
        Names(await asOwner.Content.ReadFromJsonAsync<GetUserCollectionsResponseDto>(JsonOptions)).ShouldBe(["Private Set"]);
        Names(await asAdmin.Content.ReadFromJsonAsync<GetUserCollectionsResponseDto>(JsonOptions)).ShouldBe(["Private Set"]);
    }

    [Fact(DisplayName = "When a moderator who is not the owner lists a profile, the private collection is omitted.")]
    public async Task Profile_Moderator_OmitsPrivate()
    {
        // Arrange
        await ResetStateAsync();
        var owner = await CreateTestUser("profile-mod-owner@test.com", Password);
        await SeedCollectionAsync(owner.Id, "Private Set", CollectionVisibility.Private);
        await SeedCollectionAsync(owner.Id, "Public Set", CollectionVisibility.Public);
        using var client = await ClientFor("profile-mod@test.com", "Moderator");

        // Act
        var response = await client.GetAsync($"/api/collections/user/{owner.Id}");

        // Assert
        response.StatusCode.ShouldBe(HttpStatusCode.OK);
        Names(await response.Content.ReadFromJsonAsync<GetUserCollectionsResponseDto>(JsonOptions)).ShouldBe(["Public Set"]);
    }

    private static List<string> Names(GetUserCollectionsResponseDto? body) =>
        body!.Collections.Select(item => item.Name).ToList();
}
