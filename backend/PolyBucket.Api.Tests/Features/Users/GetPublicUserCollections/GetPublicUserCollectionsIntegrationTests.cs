using System.Net;
using System.Net.Http.Headers;
using System.Text.Json;
using PolyBucket.Api.Tests.Features.ACL;
using PolyBucket.Database.Entities.Collections;
using PolyBucket.Database.Entities.Collections.Enums;
using Shouldly;
using Xunit;

namespace PolyBucket.Api.Tests.Features.Users.GetPublicUserCollections;

[Collection("TestCollection")]
public class GetPublicUserCollectionsIntegrationTests : BaseIntegrationTest
{
    public GetPublicUserCollectionsIntegrationTests(TestCollectionFixture testFixture) : base(testFixture)
    {
    }

    [Fact(DisplayName = "When a caller is anonymous, the collection list contains only public collections.")]
    public async Task GetCollections_Anonymous_ReturnsPublicOnly()
    {
        // Arrange
        await ResetStateAsync();
        var owner = await CreateTestUser("collections-public@test.com");
        AddCollection(owner.Id, "Public box", CollectionVisibility.Public, "secret-hash");
        AddCollection(owner.Id, "Private box", CollectionVisibility.Private, null);
        await DbContext.SaveChangesAsync();
        var client = Factory.CreateClient();

        // Act
        var response = await client.GetAsync($"/api/users/{owner.Id}/collections/public");

        // Assert
        var page = await Read(response);
        page.Names.ShouldBe(["Public box"]);
        page.Protected.ShouldBe([true]);
        page.Body.ShouldNotContain("secret-hash");
    }

    [Fact(DisplayName = "When the profile is private, a stranger receives 403.")]
    public async Task GetCollections_PrivateProfile_ReturnsForbidden()
    {
        // Arrange
        await ResetStateAsync();
        var owner = await CreateTestUser("collections-private@test.com");
        owner.IsProfilePublic = false;
        await DbContext.SaveChangesAsync();
        var stranger = await CreateTestUser("collections-stranger@test.com");
        var client = await ClientFor(stranger.Email);

        // Act
        var response = await client.GetAsync($"/api/users/{owner.Id}/collections/public");

        // Assert
        response.StatusCode.ShouldBe(HttpStatusCode.Forbidden);
    }

    [Fact(DisplayName = "When the owner requests collections, private collections are included.")]
    public async Task GetCollections_Owner_SeesPrivate()
    {
        // Arrange
        await ResetStateAsync();
        var owner = await CreateTestUser("collections-owner@test.com");
        AddCollection(owner.Id, "Owner private", CollectionVisibility.Private, null);
        await DbContext.SaveChangesAsync();
        var client = await ClientFor(owner.Email);

        // Act
        var response = await client.GetAsync($"/api/users/{owner.Id}/collections/public");

        // Assert
        (await Read(response)).Names.ShouldContain("Owner private");
    }

    [Fact(DisplayName = "When an admin requests collections, private collections are included.")]
    public async Task GetCollections_Admin_SeesPrivate()
    {
        // Arrange
        await ResetStateAsync();
        var owner = await CreateTestUser("collections-admin-owner@test.com");
        AddCollection(owner.Id, "Admin private", CollectionVisibility.Private, null);
        await DbContext.SaveChangesAsync();
        var admin = await CreateTestUser("collections-admin@test.com");
        var adminRole = await AclIntegrationUsers.RequireRole(DbContext, "Admin");
        await AclIntegrationUsers.SetPrimaryRole(DbContext, admin.Id, adminRole.Id);
        var client = await ClientFor(admin.Email);

        // Act
        var response = await client.GetAsync($"/api/users/{owner.Id}/collections/public");

        // Assert
        (await Read(response)).Names.ShouldContain("Admin private");
    }

    [Fact(DisplayName = "When a stranger requests collections, an unlisted collection is hidden.")]
    public async Task GetCollections_Stranger_HidesUnlisted()
    {
        // Arrange
        await ResetStateAsync();
        var owner = await CreateTestUser("collections-unlisted@test.com");
        AddCollection(owner.Id, "Unlisted box", CollectionVisibility.Unlisted, null);
        AddCollection(owner.Id, "Shown box", CollectionVisibility.Public, null);
        await DbContext.SaveChangesAsync();
        var stranger = await CreateTestUser("collections-unlisted-stranger@test.com");
        var client = await ClientFor(stranger.Email);

        // Act
        var response = await client.GetAsync($"/api/users/{owner.Id}/collections/public");

        // Assert
        var page = await Read(response);
        page.Names.ShouldContain("Shown box");
        page.Names.ShouldNotContain("Unlisted box");
    }

    [Fact(DisplayName = "When the collection page is invalid, the API returns 400.")]
    public async Task GetCollections_InvalidPage_ReturnsBadRequest()
    {
        // Arrange
        await ResetStateAsync();
        var owner = await CreateTestUser("collections-page@test.com");
        var client = Factory.CreateClient();

        // Act
        var response = await client.GetAsync($"/api/users/{owner.Id}/collections/public?page=0&pageSize=101");

        // Assert
        response.StatusCode.ShouldBe(HttpStatusCode.BadRequest);
    }

    private Guid AddCollection(Guid ownerId, string name, CollectionVisibility visibility, string? passwordHash)
    {
        var id = Guid.NewGuid();
        DbContext.Collections.Add(new Collection
        {
            Id = id,
            Name = name,
            OwnerId = ownerId,
            Visibility = visibility,
            PasswordHash = passwordHash,
            CreatedAt = DateTime.UtcNow,
            CreatedById = ownerId,
            UpdatedById = ownerId
        });
        return id;
    }

    private async Task<HttpClient> ClientFor(string email)
    {
        var client = Factory.CreateClient();
        var token = await GetAuthTokenWithClient(client, email, "TestPassword123!");
        client.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue("Bearer", token);
        return client;
    }

    private static async Task<CollectionPage> Read(HttpResponseMessage response)
    {
        response.StatusCode.ShouldBe(HttpStatusCode.OK);
        var body = await response.Content.ReadAsStringAsync();
        using var document = JsonDocument.Parse(body);
        var names = document.RootElement.GetProperty("collections").EnumerateArray()
            .Select(item => item.GetProperty("name").GetString()!)
            .ToList();
        var flags = document.RootElement.GetProperty("collections").EnumerateArray()
            .Select(item => item.GetProperty("isPasswordProtected").GetBoolean())
            .ToList();
        return new CollectionPage(names, flags, body);
    }

    private sealed record CollectionPage(List<string> Names, List<bool> Protected, string Body);
}
