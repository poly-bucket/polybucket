using System;
using System.Net;
using System.Net.Http;
using System.Text;
using System.Text.Json;
using System.Threading.Tasks;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using PolyBucket.Database.Entities.Models.Enums;
using PolyBucket.Database.Persistence;
using PolyBucket.Api.Features.Collections.Domain;
using PolyBucket.Api.Features.Collections.Domain.Enums;
using PolyBucket.Api.Tests.Factories;
using Shouldly;
using Xunit;

namespace PolyBucket.Api.Tests.Features.Collections;

[Collection("TestCollection")]
public class CollectionPasswordProtectionTests : BaseIntegrationTest
{
    public CollectionPasswordProtectionTests(TestCollectionFixture testFixture) : base(testFixture)
    {
    }

    [Fact]
    public async Task CreateCollection_WithUnlistedVisibilityAndPassword_ShouldHashPassword()
    {
        await ResetStateAsync();
        using var scope = Factory.Services.CreateScope();
        var context = scope.ServiceProvider.GetRequiredService<PolyBucketDbContext>();

        var userFactory = new TestUserFactory(context);
        var user = await userFactory.CreateTestUser();

        var command = new
        {
            name = "Test Collection",
            description = "Test Description",
            visibility = "Unlisted",
            password = "testpassword123"
        };

        var content = new StringContent(JsonSerializer.Serialize(command), Encoding.UTF8, "application/json");
        var client = Factory.CreateClient();
        client.DefaultRequestHeaders.Add("Authorization", $"Bearer {TestJwtTokens.Create(user.Id.ToString())}");

        var response = await client.PostAsync("/api/collections", content);

        response.StatusCode.ShouldBe(HttpStatusCode.OK);

        var createdCollection = await context.Collections.FirstOrDefaultAsync(c => c.Name == "Test Collection");
        createdCollection.ShouldNotBeNull();
        createdCollection!.OwnerId.ShouldBe(user.Id);
        createdCollection.Visibility.ShouldBe(CollectionVisibility.Unlisted);
        createdCollection.PasswordHash.ShouldNotBeNull();
        createdCollection.PasswordHash.ShouldNotBeEmpty();
    }

    [Fact]
    public async Task AccessCollection_WithCorrectPassword_ShouldReturnCollection()
    {
        await ResetStateAsync();
        using var scope = Factory.Services.CreateScope();
        var context = scope.ServiceProvider.GetRequiredService<PolyBucketDbContext>();

        var userFactory = new TestUserFactory(context);
        var user = await userFactory.CreateTestUser();

        var collection = new Collection
        {
            Id = Guid.NewGuid(),
            Name = "Password Protected Collection",
            Description = "Test Description",
            Visibility = CollectionVisibility.Unlisted,
            OwnerId = user.Id,
            PasswordHash = BCrypt.Net.BCrypt.HashPassword("testpassword123")
        };
        await context.Collections.AddAsync(collection);
        await context.SaveChangesAsync();

        var accessCommand = new
        {
            collectionId = collection.Id,
            password = "testpassword123"
        };

        var content = new StringContent(JsonSerializer.Serialize(accessCommand), Encoding.UTF8, "application/json");
        var client = Factory.CreateClient();

        var response = await client.PostAsync($"/api/collections/{collection.Id}/access", content);

        response.StatusCode.ShouldBe(HttpStatusCode.OK);

        var responseContent = await response.Content.ReadAsStringAsync();
        responseContent.ShouldNotContain("passwordHash", Case.Insensitive);
        responseContent.ShouldNotContain("salt", Case.Insensitive);

        using var document = JsonDocument.Parse(responseContent);
        var root = document.RootElement;
        root.GetProperty("id").GetGuid().ShouldBe(collection.Id);
        root.GetProperty("name").GetString().ShouldBe("Password Protected Collection");
        root.GetProperty("isPasswordProtected").GetBoolean().ShouldBeTrue();
    }

    [Fact]
    public async Task AccessCollection_WithIncorrectPassword_ShouldReturnUnauthorized()
    {
        await ResetStateAsync();
        using var scope = Factory.Services.CreateScope();
        var context = scope.ServiceProvider.GetRequiredService<PolyBucketDbContext>();

        var userFactory = new TestUserFactory(context);
        var user = await userFactory.CreateTestUser();

        var collection = new Collection
        {
            Id = Guid.NewGuid(),
            Name = "Password Protected Collection",
            Description = "Test Description",
            Visibility = CollectionVisibility.Unlisted,
            OwnerId = user.Id,
            PasswordHash = BCrypt.Net.BCrypt.HashPassword("testpassword123")
        };
        await context.Collections.AddAsync(collection);
        await context.SaveChangesAsync();

        var accessCommand = new
        {
            collectionId = collection.Id,
            password = "wrongpassword"
        };

        var content = new StringContent(JsonSerializer.Serialize(accessCommand), Encoding.UTF8, "application/json");
        var client = Factory.CreateClient();

        var response = await client.PostAsync($"/api/collections/{collection.Id}/access", content);

        response.StatusCode.ShouldBe(HttpStatusCode.Unauthorized);
    }

    [Fact]
    public async Task AccessCollection_WithoutPassword_ShouldReturnUnauthorized()
    {
        await ResetStateAsync();
        using var scope = Factory.Services.CreateScope();
        var context = scope.ServiceProvider.GetRequiredService<PolyBucketDbContext>();

        var userFactory = new TestUserFactory(context);
        var user = await userFactory.CreateTestUser();

        var collection = new Collection
        {
            Id = Guid.NewGuid(),
            Name = "Password Protected Collection",
            Description = "Test Description",
            Visibility = CollectionVisibility.Unlisted,
            OwnerId = user.Id,
            PasswordHash = BCrypt.Net.BCrypt.HashPassword("testpassword123")
        };
        await context.Collections.AddAsync(collection);
        await context.SaveChangesAsync();

        var accessCommand = new
        {
            collectionId = collection.Id
        };

        var content = new StringContent(JsonSerializer.Serialize(accessCommand), Encoding.UTF8, "application/json");
        var client = Factory.CreateClient();

        var response = await client.PostAsync($"/api/collections/{collection.Id}/access", content);

        response.StatusCode.ShouldBe(HttpStatusCode.Unauthorized);
    }

    [Fact(DisplayName = "When the owner opens an unlisted collection, GetCollectionById returns the models without a password.")]
    public async Task GetCollectionById_OwnerOfPasswordProtectedUnlisted_ReturnsCollectionAndModel()
    {
        // Arrange
        var seeded = await SeedShelfAsync(CollectionVisibility.Unlisted, "testpassword123");
        using var client = ClientFor(seeded.Owner);

        // Act
        var response = await client.GetAsync($"/api/collections/{seeded.CollectionId}");

        // Assert
        await AssertModelVisible(response, seeded.CollectionId, seeded.ModelName);
    }

    [Fact(DisplayName = "When another user opens a password-protected unlisted collection, GetCollectionById returns Unauthorized.")]
    public async Task GetCollectionById_OtherUserOfPasswordProtectedUnlisted_ReturnsUnauthorized()
    {
        // Arrange
        var seeded = await SeedShelfAsync(CollectionVisibility.Unlisted, "testpassword123");
        using var client = ClientFor(seeded.Other);

        // Act
        var response = await client.GetAsync($"/api/collections/{seeded.CollectionId}");

        // Assert
        await AssertModelHidden(response, HttpStatusCode.Unauthorized, seeded.ModelName);
    }

    [Fact(DisplayName = "When an anonymous visitor opens a password-protected unlisted collection, GetCollectionById returns Unauthorized.")]
    public async Task GetCollectionById_AnonymousOfPasswordProtectedUnlisted_ReturnsUnauthorized()
    {
        // Arrange
        var seeded = await SeedShelfAsync(CollectionVisibility.Unlisted, "testpassword123");
        using var client = ClientFor(null);

        // Act
        var response = await client.GetAsync($"/api/collections/{seeded.CollectionId}");

        // Assert
        await AssertModelHidden(response, HttpStatusCode.Unauthorized, seeded.ModelName);
    }

    [Fact(DisplayName = "When an anonymous visitor opens an unlisted collection with no password, GetCollectionById returns the models.")]
    public async Task GetCollectionById_AnonymousOfOpenUnlisted_ReturnsCollectionAndModel()
    {
        // Arrange
        var seeded = await SeedShelfAsync(CollectionVisibility.Unlisted, null);
        using var client = ClientFor(null);

        // Act
        var response = await client.GetAsync($"/api/collections/{seeded.CollectionId}");

        // Assert
        await AssertModelVisible(response, seeded.CollectionId, seeded.ModelName);
    }

    [Fact(DisplayName = "When another user opens a private collection, GetCollectionById returns NotFound.")]
    public async Task GetCollectionById_OtherUserOfPrivate_ReturnsNotFound()
    {
        // Arrange
        var seeded = await SeedShelfAsync(CollectionVisibility.Private, null);
        using var client = ClientFor(seeded.Other);

        // Act
        var response = await client.GetAsync($"/api/collections/{seeded.CollectionId}");

        // Assert
        await AssertModelHidden(response, HttpStatusCode.NotFound, seeded.ModelName);
    }

    [Fact(DisplayName = "When the collection id does not exist, GetCollectionById returns NotFound.")]
    public async Task GetCollectionById_UnknownId_ReturnsNotFound()
    {
        // Arrange
        await ResetStateAsync();
        using var client = ClientFor(null);

        // Act
        var response = await client.GetAsync($"/api/collections/{Guid.NewGuid()}");

        // Assert
        response.StatusCode.ShouldBe(HttpStatusCode.NotFound);
    }

    [Fact(DisplayName = "When the owner accesses an unlisted collection, the access endpoint does not require the password.")]
    public async Task AccessCollection_OwnerWithoutPassword_ReturnsCollection()
    {
        // Arrange
        var seeded = await SeedShelfAsync(CollectionVisibility.Unlisted, "testpassword123");
        using var client = ClientFor(seeded.Owner);
        var content = AccessBody(seeded.CollectionId, null);

        // Act
        var response = await client.PostAsync($"/api/collections/{seeded.CollectionId}/access", content);

        // Assert
        await AssertModelVisible(response, seeded.CollectionId, seeded.ModelName);
    }

    [Fact(DisplayName = "When an unlisted collection has no password, anonymous access returns the models.")]
    public async Task AccessCollection_OpenUnlistedWithoutPassword_ReturnsCollection()
    {
        // Arrange
        var seeded = await SeedShelfAsync(CollectionVisibility.Unlisted, null);
        using var client = ClientFor(null);
        var content = AccessBody(seeded.CollectionId, null);

        // Act
        var response = await client.PostAsync($"/api/collections/{seeded.CollectionId}/access", content);

        // Assert
        await AssertModelVisible(response, seeded.CollectionId, seeded.ModelName);
    }

    [Fact(DisplayName = "When the owner sets a new unlisted password and then makes the collection public, the hash changes and is then cleared.")]
    public async Task UpdateCollection_PasswordThenPublic_ReplacesThenClearsHash()
    {
        // Arrange
        var seeded = await SeedShelfAsync(CollectionVisibility.Unlisted, "testpassword123");
        using var scope = Factory.Services.CreateScope();
        var context = scope.ServiceProvider.GetRequiredService<PolyBucketDbContext>();
        var originalHash = (await context.Collections.FindAsync(seeded.CollectionId))!.PasswordHash;
        using var client = ClientFor(seeded.Owner);

        // Act
        var passwordResponse = await client.PutAsync(
            $"/api/collections/{seeded.CollectionId}",
            JsonBody(new
            {
                id = seeded.CollectionId,
                name = "Shared Shelf",
                visibility = "Unlisted",
                password = "new-shelf-key"
            }));

        // Assert
        passwordResponse.StatusCode.ShouldBe(HttpStatusCode.OK);
        context.ChangeTracker.Clear();
        var updated = await context.Collections.FindAsync(seeded.CollectionId);
        updated.ShouldNotBeNull();
        updated!.PasswordHash.ShouldNotBe(originalHash);
        BCrypt.Net.BCrypt.Verify("new-shelf-key", updated.PasswordHash).ShouldBeTrue();

        // Act
        var publicResponse = await client.PutAsync(
            $"/api/collections/{seeded.CollectionId}",
            JsonBody(new
            {
                id = seeded.CollectionId,
                name = "Shared Shelf",
                visibility = "Public"
            }));

        // Assert
        publicResponse.StatusCode.ShouldBe(HttpStatusCode.OK);
        context.ChangeTracker.Clear();
        var published = await context.Collections.FindAsync(seeded.CollectionId);
        published.ShouldNotBeNull();
        published!.PasswordHash.ShouldBeNull();
        published.Visibility.ShouldBe(CollectionVisibility.Public);
    }

    [Fact(DisplayName = "When another user lists a profile, unlisted collections stay hidden and public collections stay visible.")]
    public async Task GetPublicUserCollections_OtherUser_HidesUnlistedAndShowsPublic()
    {
        // Arrange
        await ResetStateAsync();
        using var scope = Factory.Services.CreateScope();
        var context = scope.ServiceProvider.GetRequiredService<PolyBucketDbContext>();
        var users = new TestUserFactory(context);
        var owner = await users.CreateTestUser();
        var viewer = await users.CreateTestUser();
        owner.IsProfilePublic = true;
        context.Collections.AddRange(
            new Collection
            {
                Id = Guid.NewGuid(),
                Name = "Visible Shelf",
                Visibility = CollectionVisibility.Public,
                OwnerId = owner.Id,
                CreatedAt = DateTime.UtcNow
            },
            new Collection
            {
                Id = Guid.NewGuid(),
                Name = "Hidden Shelf",
                Visibility = CollectionVisibility.Unlisted,
                OwnerId = owner.Id,
                PasswordHash = BCrypt.Net.BCrypt.HashPassword("testpassword123"),
                CreatedAt = DateTime.UtcNow
            });
        await context.SaveChangesAsync();
        using var client = ClientFor(viewer);

        // Act
        var response = await client.GetAsync($"/api/users/{owner.Id}/collections/public");

        // Assert
        response.StatusCode.ShouldBe(HttpStatusCode.OK);
        var body = await response.Content.ReadAsStringAsync();
        body.ShouldContain("Visible Shelf");
        body.ShouldNotContain("Hidden Shelf");
    }

    private async Task<SeededShelf> SeedShelfAsync(CollectionVisibility visibility, string? password)
    {
        await ResetStateAsync();
        using var scope = Factory.Services.CreateScope();
        var context = scope.ServiceProvider.GetRequiredService<PolyBucketDbContext>();
        var users = new TestUserFactory(context);
        var owner = await users.CreateTestUser();
        var other = await users.CreateTestUser();
        const string modelName = "Shelf Bracket";
        var model = new Model
        {
            Id = Guid.NewGuid(),
            Name = modelName,
            Description = "A bracket",
            AuthorId = owner.Id,
            Privacy = PrivacySettings.Public,
            CreatedAt = DateTime.UtcNow,
            UpdatedAt = DateTime.UtcNow
        };
        var collection = new Collection
        {
            Id = Guid.NewGuid(),
            Name = "Shared Shelf",
            Description = "Link target",
            Visibility = visibility,
            OwnerId = owner.Id,
            PasswordHash = password == null ? null : BCrypt.Net.BCrypt.HashPassword(password),
            CreatedAt = DateTime.UtcNow
        };
        collection.CollectionModels.Add(new CollectionModel
        {
            Model = model,
            AddedAt = DateTime.UtcNow
        });
        context.Collections.Add(collection);
        await context.SaveChangesAsync();
        return new SeededShelf(owner, other, collection.Id, modelName);
    }

    private HttpClient ClientFor(User? user)
    {
        var client = Factory.CreateClient();
        if (user != null)
        {
            client.DefaultRequestHeaders.Add("Authorization", $"Bearer {TestJwtTokens.Create(user.Id.ToString())}");
        }

        return client;
    }

    private static StringContent AccessBody(Guid collectionId, string? password)
    {
        var payload = password == null
            ? (object)new { collectionId }
            : new { collectionId, password };
        return JsonBody(payload);
    }

    private static StringContent JsonBody(object payload)
    {
        return new StringContent(JsonSerializer.Serialize(payload), Encoding.UTF8, "application/json");
    }

    private static async Task AssertModelVisible(HttpResponseMessage response, Guid collectionId, string modelName)
    {
        response.StatusCode.ShouldBe(HttpStatusCode.OK);
        var body = await response.Content.ReadAsStringAsync();
        body.ShouldNotContain("passwordHash", Case.Insensitive);
        using var document = JsonDocument.Parse(body);
        var root = document.RootElement;
        root.GetProperty("id").GetGuid().ShouldBe(collectionId);
        root.GetProperty("collectionModels")[0].GetProperty("model").GetProperty("name").GetString().ShouldBe(modelName);
    }

    private static async Task AssertModelHidden(HttpResponseMessage response, HttpStatusCode status, string modelName)
    {
        response.StatusCode.ShouldBe(status);
        var body = await response.Content.ReadAsStringAsync();
        body.ShouldNotContain(modelName);
    }

    private sealed record SeededShelf(User Owner, User Other, Guid CollectionId, string ModelName);
}
