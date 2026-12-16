using System.Net;
using System.Net.Http.Json;
using Microsoft.EntityFrameworkCore;
using PolyBucket.Api.Features.Categories.CreateCategory.Domain;
using PolyBucket.Api.Tests;
using PolyBucket.Api.Tests.Features.Categories;
using Shouldly;

namespace PolyBucket.Api.Tests.Features.Categories.UpdateCategory;

[Collection("TestCollection")]
public class UpdateCategoryIntegrationTests : CategoriesIntegrationTest
{
    public UpdateCategoryIntegrationTests(TestCollectionFixture testFixture) : base(testFixture)
    {
    }

    [Fact(DisplayName = "When the caller is anonymous, PUT /api/admin/categories/{id} returns Unauthorized.")]
    public async Task UpdateCategory_Anonymous_ReturnsUnauthorized()
    {
        // Arrange
        await ResetStateAsync();
        using var client = Factory.CreateClient();

        // Act
        var response = await client.PutAsJsonAsync($"/api/admin/categories/{Guid.NewGuid()}", new { id = Guid.NewGuid(), name = "Anon" });

        // Assert
        response.StatusCode.ShouldBe(HttpStatusCode.Unauthorized);
    }

    [Fact(DisplayName = "When the caller lacks manage-categories, PUT /api/admin/categories/{id} returns Forbidden.")]
    public async Task UpdateCategory_User_ReturnsForbidden()
    {
        // Arrange
        await ResetStateAsync();
        using var client = await ClientFor("update-user@test.com", "User");
        var id = Guid.NewGuid();

        // Act
        var response = await client.PutAsJsonAsync($"/api/admin/categories/{id}", new { id, name = "Denied" });

        // Assert
        response.StatusCode.ShouldBe(HttpStatusCode.Forbidden);
    }

    [Fact(DisplayName = "When an admin updates a category, the stored name and description are trimmed.")]
    public async Task UpdateCategory_Admin_TrimsAndSetsUpdater()
    {
        // Arrange
        await ResetStateAsync();
        var (client, admin) = await AdminClient("update-admin@test.com");
        using var _ = client;
        var created = await CreateAsync(client, "Original");

        // Act
        var response = await client.PutAsJsonAsync($"/api/admin/categories/{created.Id}", new
        {
            id = created.Id,
            name = "  Trimmed  ",
            description = "  Desc  ",
            color = "#abc"
        });

        // Assert
        response.StatusCode.ShouldBe(HttpStatusCode.OK);
        DbContext.ChangeTracker.Clear();
        var row = await DbContext.Categories.AsNoTracking().SingleAsync(category => category.Id == created.Id);
        row.Name.ShouldBe("Trimmed");
        row.Description.ShouldBe("Desc");
        row.Color.ShouldBe("#abc");
        row.UpdatedById.ShouldBe(admin.Id);
    }

    [Fact(DisplayName = "When the extra role has manage-categories, PUT /api/admin/categories/{id} returns Ok.")]
    public async Task UpdateCategory_ExtraRole_ReturnsOk()
    {
        // Arrange
        await ResetStateAsync();
        var owner = await CreateTestUser("update-extra-owner@test.com", Password);
        var category = await SeedCategoryAsync(owner.Id, "Extra");
        using var client = await ClientWithCategoryPermission("update-extra@test.com");

        // Act
        var response = await client.PutAsJsonAsync($"/api/admin/categories/{category.Id}", new { id = category.Id, name = "Renamed" });

        // Assert
        response.StatusCode.ShouldBe(HttpStatusCode.OK);
        DbContext.ChangeTracker.Clear();
        (await DbContext.Categories.AsNoTracking().SingleAsync(item => item.Id == category.Id)).Name.ShouldBe("Renamed");
    }

    [Fact(DisplayName = "When the route id and the body id differ, PUT /api/admin/categories/{id} returns BadRequest.")]
    public async Task UpdateCategory_IdMismatch_ReturnsBadRequest()
    {
        // Arrange
        await ResetStateAsync();
        var (client, admin) = await AdminClient("update-mismatch@test.com");
        using var _ = client;
        var category = await SeedCategoryAsync(admin.Id, "Stable");

        // Act
        var response = await client.PutAsJsonAsync($"/api/admin/categories/{category.Id}", new { id = Guid.NewGuid(), name = "Changed" });

        // Assert
        response.StatusCode.ShouldBe(HttpStatusCode.BadRequest);
        DbContext.ChangeTracker.Clear();
        (await DbContext.Categories.AsNoTracking().SingleAsync(item => item.Id == category.Id)).Name.ShouldBe("Stable");
    }

    [Fact(DisplayName = "When the name, description, or color is invalid, PUT /api/admin/categories/{id} returns BadRequest.")]
    public async Task UpdateCategory_InvalidFields_ReturnBadRequest()
    {
        // Arrange
        await ResetStateAsync();
        var (client, admin) = await AdminClient("update-bad@test.com");
        using var _ = client;
        var category = await SeedCategoryAsync(admin.Id, "Stable", "Keep", color: "#fff");

        // Act
        var emptyName = await client.PutAsJsonAsync(Url(category.Id), new { id = category.Id, name = "" });
        var longName = await client.PutAsJsonAsync(Url(category.Id), new { id = category.Id, name = new string('N', 101) });
        var longDescription = await client.PutAsJsonAsync(Url(category.Id), new { id = category.Id, name = "Stable", description = new string('D', 2001) });
        var badColor = await client.PutAsJsonAsync(Url(category.Id), new { id = category.Id, name = "Stable", color = "blue" });

        // Assert
        emptyName.StatusCode.ShouldBe(HttpStatusCode.BadRequest);
        longName.StatusCode.ShouldBe(HttpStatusCode.BadRequest);
        longDescription.StatusCode.ShouldBe(HttpStatusCode.BadRequest);
        badColor.StatusCode.ShouldBe(HttpStatusCode.BadRequest);
        DbContext.ChangeTracker.Clear();
        var row = await DbContext.Categories.AsNoTracking().SingleAsync(item => item.Id == category.Id);
        row.Name.ShouldBe("Stable");
        row.Description.ShouldBe("Keep");
        row.Color.ShouldBe("#fff");
    }

    [Fact(DisplayName = "When the color is empty or a short hex code, PUT /api/admin/categories/{id} returns Ok.")]
    public async Task UpdateCategory_ValidColors_ReturnOk()
    {
        // Arrange
        await ResetStateAsync();
        var (client, admin) = await AdminClient("update-color@test.com");
        using var _ = client;
        var category = await SeedCategoryAsync(admin.Id, "Paint", color: "#fff");

        // Act
        var empty = await client.PutAsJsonAsync(Url(category.Id), new { id = category.Id, name = "Paint", color = "" });
        DbContext.ChangeTracker.Clear();
        var afterEmpty = await DbContext.Categories.AsNoTracking().SingleAsync(item => item.Id == category.Id);
        var shortHex = await client.PutAsJsonAsync(Url(category.Id), new { id = category.Id, name = "Paint", color = "#abc" });

        // Assert
        empty.StatusCode.ShouldBe(HttpStatusCode.OK);
        afterEmpty.Color.ShouldBe(string.Empty);
        shortHex.StatusCode.ShouldBe(HttpStatusCode.OK);
        DbContext.ChangeTracker.Clear();
        (await DbContext.Categories.AsNoTracking().SingleAsync(item => item.Id == category.Id)).Color.ShouldBe("#abc");
    }

    [Fact(DisplayName = "When another category has the name, PUT /api/admin/categories/{id} returns BadRequest.")]
    public async Task UpdateCategory_DuplicateName_ReturnsBadRequest()
    {
        // Arrange
        await ResetStateAsync();
        var (client, admin) = await AdminClient("update-dup@test.com");
        using var _ = client;
        await SeedCategoryAsync(admin.Id, "Taken");
        var category = await SeedCategoryAsync(admin.Id, "Mine");

        // Act
        var response = await client.PutAsJsonAsync(Url(category.Id), new { id = category.Id, name = "taken" });

        // Assert
        response.StatusCode.ShouldBe(HttpStatusCode.BadRequest);
        (await response.Content.ReadAsStringAsync()).ShouldContain("already exists");
        DbContext.ChangeTracker.Clear();
        (await DbContext.Categories.AsNoTracking().SingleAsync(item => item.Id == category.Id)).Name.ShouldBe("Mine");
    }

    [Fact(DisplayName = "When the same category changes letter case, PUT /api/admin/categories/{id} returns Ok.")]
    public async Task UpdateCategory_SameIdDifferentCase_ReturnsOk()
    {
        // Arrange
        await ResetStateAsync();
        var (client, admin) = await AdminClient("update-case@test.com");
        using var _ = client;
        var category = await SeedCategoryAsync(admin.Id, "Tools");

        // Act
        var response = await client.PutAsJsonAsync(Url(category.Id), new { id = category.Id, name = "TOOLS" });

        // Assert
        response.StatusCode.ShouldBe(HttpStatusCode.OK);
        DbContext.ChangeTracker.Clear();
        (await DbContext.Categories.AsNoTracking().SingleAsync(item => item.Id == category.Id)).Name.ShouldBe("TOOLS");
    }

    [Fact(DisplayName = "When the category is unknown or soft-deleted, PUT /api/admin/categories/{id} returns BadRequest.")]
    public async Task UpdateCategory_MissingOrDeleted_ReturnsBadRequest()
    {
        // Arrange
        await ResetStateAsync();
        var (client, admin) = await AdminClient("update-missing@test.com");
        using var _ = client;
        var deleted = await SeedCategoryAsync(admin.Id, "Gone", deletedAt: DateTime.UtcNow);
        var unknownId = Guid.NewGuid();

        // Act
        var unknown = await client.PutAsJsonAsync(Url(unknownId), new { id = unknownId, name = "Missing" });
        var softDeleted = await client.PutAsJsonAsync(Url(deleted.Id), new { id = deleted.Id, name = "Back" });

        // Assert
        unknown.StatusCode.ShouldBe(HttpStatusCode.BadRequest);
        (await unknown.Content.ReadAsStringAsync()).ShouldContain("not found");
        softDeleted.StatusCode.ShouldBe(HttpStatusCode.BadRequest);
        (await softDeleted.Content.ReadAsStringAsync()).ShouldContain("not found");
    }

    [Fact(DisplayName = "When description and color are null, PUT /api/admin/categories/{id} returns BadRequest and keeps the row.")]
    public async Task UpdateCategory_NullDescriptionAndColor_ReturnsBadRequest()
    {
        // Arrange
        await ResetStateAsync();
        var (client, admin) = await AdminClient("update-null@test.com");
        using var _ = client;
        var category = await SeedCategoryAsync(admin.Id, "Kept", "Keep", color: "#fff");

        // Act
        var response = await client.PutAsJsonAsync(Url(category.Id), new { id = category.Id, name = "Kept", description = (string?)null, color = (string?)null });

        // Assert
        response.StatusCode.ShouldBe(HttpStatusCode.BadRequest);
        DbContext.ChangeTracker.Clear();
        var row = await DbContext.Categories.AsNoTracking().SingleAsync(item => item.Id == category.Id);
        row.Description.ShouldBe("Keep");
        row.Color.ShouldBe("#fff");
    }

    private static string Url(Guid id) => $"/api/admin/categories/{id}";

    private static async Task<CreateCategoryResponse> CreateAsync(HttpClient client, string name)
    {
        var response = await client.PostAsJsonAsync("/api/admin/categories", new { name });
        response.StatusCode.ShouldBe(HttpStatusCode.Created);
        var body = await response.Content.ReadFromJsonAsync<CreateCategoryResponse>();
        body.ShouldNotBeNull();
        return body;
    }
}
