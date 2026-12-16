using System.Net;
using System.Net.Http.Json;
using Microsoft.EntityFrameworkCore;
using PolyBucket.Api.Features.Categories.CreateCategory.Domain;
using PolyBucket.Api.Features.Categories.DeleteCategory.Domain;
using PolyBucket.Api.Tests;
using PolyBucket.Api.Tests.Features.Categories;
using Shouldly;

namespace PolyBucket.Api.Tests.Features.Categories.DeleteCategory;

[Collection("TestCollection")]
public class DeleteCategoryIntegrationTests : CategoriesIntegrationTest
{
    public DeleteCategoryIntegrationTests(TestCollectionFixture testFixture) : base(testFixture)
    {
    }

    [Fact(DisplayName = "When the caller is anonymous, DELETE /api/admin/categories/{id} returns Unauthorized.")]
    public async Task DeleteCategory_Anonymous_ReturnsUnauthorized()
    {
        // Arrange
        await ResetStateAsync();
        using var client = Factory.CreateClient();

        // Act
        var response = await client.DeleteAsync($"/api/admin/categories/{Guid.NewGuid()}");

        // Assert
        response.StatusCode.ShouldBe(HttpStatusCode.Unauthorized);
    }

    [Fact(DisplayName = "When the caller lacks manage-categories, DELETE /api/admin/categories/{id} returns Forbidden.")]
    public async Task DeleteCategory_User_ReturnsForbidden()
    {
        // Arrange
        await ResetStateAsync();
        using var client = await ClientFor("delete-user@test.com", "User");

        // Act
        var response = await client.DeleteAsync($"/api/admin/categories/{Guid.NewGuid()}");

        // Assert
        response.StatusCode.ShouldBe(HttpStatusCode.Forbidden);
    }

    [Fact(DisplayName = "When an admin deletes a category, the row is soft-deleted and a later get returns NotFound.")]
    public async Task DeleteCategory_Admin_SoftDeletes()
    {
        // Arrange
        await ResetStateAsync();
        var (client, admin) = await AdminClient("delete-admin@test.com");
        using var _ = client;
        var created = await CreateAsync(client, "Gone");

        // Act
        var response = await client.DeleteAsync($"/api/admin/categories/{created.Id}");

        // Assert
        response.StatusCode.ShouldBe(HttpStatusCode.OK);
        var body = await response.Content.ReadFromJsonAsync<DeleteCategoryResponse>();
        body.ShouldNotBeNull();
        body.Success.ShouldBeTrue();
        body.DeletedById.ShouldBe(admin.Id);
        body.DeletedAt.ShouldNotBe(default);
        DbContext.ChangeTracker.Clear();
        var row = await DbContext.Categories.AsNoTracking().SingleAsync(category => category.Id == created.Id);
        row.DeletedAt.ShouldNotBeNull();
        row.DeletedById.ShouldBe(admin.Id);
        var followUp = await client.GetAsync($"/api/admin/categories/{created.Id}");
        followUp.StatusCode.ShouldBe(HttpStatusCode.NotFound);
    }

    [Fact(DisplayName = "When the extra role has manage-categories, DELETE /api/admin/categories/{id} returns Ok.")]
    public async Task DeleteCategory_ExtraRole_ReturnsOk()
    {
        // Arrange
        await ResetStateAsync();
        var owner = await CreateTestUser("delete-extra-owner@test.com", Password);
        var category = await SeedCategoryAsync(owner.Id, "Extra");
        using var client = await ClientWithCategoryPermission("delete-extra@test.com");

        // Act
        var response = await client.DeleteAsync($"/api/admin/categories/{category.Id}");

        // Assert
        response.StatusCode.ShouldBe(HttpStatusCode.OK);
        DbContext.ChangeTracker.Clear();
        (await DbContext.Categories.AsNoTracking().SingleAsync(item => item.Id == category.Id)).DeletedAt.ShouldNotBeNull();
    }

    [Fact(DisplayName = "When the id is unknown, DELETE /api/admin/categories/{id} returns BadRequest.")]
    public async Task DeleteCategory_Unknown_ReturnsBadRequest()
    {
        // Arrange
        await ResetStateAsync();
        using var client = await ClientFor("delete-missing@test.com", "Admin");

        // Act
        var response = await client.DeleteAsync($"/api/admin/categories/{Guid.NewGuid()}");

        // Assert
        response.StatusCode.ShouldBe(HttpStatusCode.BadRequest);
        (await response.Content.ReadAsStringAsync()).ShouldContain("not found");
    }

    [Fact(DisplayName = "When a live model uses the category, DELETE /api/admin/categories/{id} returns BadRequest.")]
    public async Task DeleteCategory_InUse_ReturnsBadRequest()
    {
        // Arrange
        await ResetStateAsync();
        var (client, admin) = await AdminClient("delete-used@test.com");
        using var _ = client;
        var category = await SeedCategoryAsync(admin.Id, "Used");
        await SeedModelAsync(admin.Id, category);

        // Act
        var response = await client.DeleteAsync($"/api/admin/categories/{category.Id}");

        // Assert
        response.StatusCode.ShouldBe(HttpStatusCode.BadRequest);
        (await response.Content.ReadAsStringAsync()).ShouldContain("in use");
        DbContext.ChangeTracker.Clear();
        (await DbContext.Categories.AsNoTracking().SingleAsync(item => item.Id == category.Id)).DeletedAt.ShouldBeNull();
    }

    [Fact(DisplayName = "When only a soft-deleted model uses the category, DELETE /api/admin/categories/{id} returns Ok.")]
    public async Task DeleteCategory_DeletedModel_ReturnsOk()
    {
        // Arrange
        await ResetStateAsync();
        var (client, admin) = await AdminClient("delete-old-model@test.com");
        using var _ = client;
        var category = await SeedCategoryAsync(admin.Id, "Free");
        await SeedModelAsync(admin.Id, category, deletedAt: DateTime.UtcNow);

        // Act
        var response = await client.DeleteAsync($"/api/admin/categories/{category.Id}");

        // Assert
        response.StatusCode.ShouldBe(HttpStatusCode.OK);
        DbContext.ChangeTracker.Clear();
        (await DbContext.Categories.AsNoTracking().SingleAsync(item => item.Id == category.Id)).DeletedAt.ShouldNotBeNull();
    }

    [Fact(DisplayName = "When the category is already deleted, DELETE /api/admin/categories/{id} returns BadRequest.")]
    public async Task DeleteCategory_SecondDelete_ReturnsBadRequest()
    {
        // Arrange
        await ResetStateAsync();
        using var client = (await AdminClient("delete-twice@test.com")).Client;
        var created = await CreateAsync(client, "Twice");
        var first = await client.DeleteAsync($"/api/admin/categories/{created.Id}");
        first.StatusCode.ShouldBe(HttpStatusCode.OK);

        // Act
        var response = await client.DeleteAsync($"/api/admin/categories/{created.Id}");

        // Assert
        response.StatusCode.ShouldBe(HttpStatusCode.BadRequest);
        (await response.Content.ReadAsStringAsync()).ShouldContain("not found");
    }

    private static async Task<CreateCategoryResponse> CreateAsync(HttpClient client, string name)
    {
        var response = await client.PostAsJsonAsync("/api/admin/categories", new { name });
        response.StatusCode.ShouldBe(HttpStatusCode.Created);
        var body = await response.Content.ReadFromJsonAsync<CreateCategoryResponse>();
        body.ShouldNotBeNull();
        return body;
    }
}
