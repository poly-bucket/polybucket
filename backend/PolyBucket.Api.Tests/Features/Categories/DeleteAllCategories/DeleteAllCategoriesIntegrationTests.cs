using System.Net;
using System.Net.Http.Json;
using Microsoft.EntityFrameworkCore;
using PolyBucket.Api.Features.Categories.DeleteAllCategories.Domain;
using PolyBucket.Api.Tests;
using PolyBucket.Api.Tests.Features.Categories;
using Shouldly;

namespace PolyBucket.Api.Tests.Features.Categories.DeleteAllCategories;

[Collection("TestCollection")]
public class DeleteAllCategoriesIntegrationTests : CategoriesIntegrationTest
{
    public DeleteAllCategoriesIntegrationTests(TestCollectionFixture testFixture) : base(testFixture)
    {
    }

    [Fact(DisplayName = "When the caller is anonymous, DELETE /api/admin/categories/delete-all returns Unauthorized.")]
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

    [Fact(DisplayName = "When the caller lacks manage-categories, DELETE /api/admin/categories/delete-all returns Forbidden.")]
    public async Task DeleteAll_User_ReturnsForbidden()
    {
        // Arrange
        await ResetStateAsync();
        using var client = await ClientFor("delete-all-user@test.com", "User");

        // Act
        var response = await DeleteAllAsync(client, new { adminPassword = "secret" });

        // Assert
        response.StatusCode.ShouldBe(HttpStatusCode.Forbidden);
    }

    [Fact(DisplayName = "When an admin deletes every category, the active rows are soft-deleted.")]
    public async Task DeleteAll_Admin_SoftDeletesActiveRows()
    {
        // Arrange
        await ResetStateAsync();
        var (client, admin) = await AdminClient("delete-all-admin@test.com");
        using var _ = client;
        var category = await SeedCategoryAsync(admin.Id, "Gone");

        // Act
        var response = await DeleteAllAsync(client, new { adminPassword = Password });

        // Assert
        response.StatusCode.ShouldBe(HttpStatusCode.OK);
        var body = await response.Content.ReadFromJsonAsync<DeleteAllCategoriesResponse>();
        body.ShouldNotBeNull();
        body.Success.ShouldBeTrue();
        body.DeletedCount.ShouldBe(1);
        DbContext.ChangeTracker.Clear();
        var row = await DbContext.Categories.AsNoTracking().SingleAsync(item => item.Id == category.Id);
        row.DeletedAt.ShouldNotBeNull();
        row.DeletedById.ShouldBe(admin.Id);
    }

    [Fact(DisplayName = "When the extra role has manage-categories, DELETE /api/admin/categories/delete-all returns Ok.")]
    public async Task DeleteAll_ExtraRole_ReturnsOk()
    {
        // Arrange
        await ResetStateAsync();
        using var client = await ClientWithCategoryPermission("delete-all-extra@test.com");

        // Act
        var response = await DeleteAllAsync(client, new { adminPassword = "secret" });

        // Assert
        response.StatusCode.ShouldBe(HttpStatusCode.OK);
        var body = await response.Content.ReadFromJsonAsync<DeleteAllCategoriesResponse>();
        body!.Success.ShouldBeTrue();
        body.DeletedCount.ShouldBe(0);
    }

    [Fact(DisplayName = "When the password is missing or longer than 100 characters, DELETE /api/admin/categories/delete-all returns BadRequest.")]
    public async Task DeleteAll_InvalidPassword_ReturnsBadRequest()
    {
        // Arrange
        await ResetStateAsync();
        var (client, admin) = await AdminClient("delete-all-bad@test.com");
        using var _ = client;
        var category = await SeedCategoryAsync(admin.Id, "Kept");

        // Act
        var missing = await DeleteAllAsync(client, new { });
        var longPassword = await DeleteAllAsync(client, new { adminPassword = new string('p', 101) });

        // Assert
        missing.StatusCode.ShouldBe(HttpStatusCode.BadRequest);
        longPassword.StatusCode.ShouldBe(HttpStatusCode.BadRequest);
        DbContext.ChangeTracker.Clear();
        (await DbContext.Categories.AsNoTracking().SingleAsync(item => item.Id == category.Id)).DeletedAt.ShouldBeNull();
    }

    [Fact(DisplayName = "When the password is not the account password, DELETE /api/admin/categories/delete-all still soft-deletes the rows.")]
    public async Task DeleteAll_WrongPassword_StillDeletes()
    {
        // Arrange
        await ResetStateAsync();
        var (client, admin) = await AdminClient("delete-all-wrong@test.com");
        using var _ = client;
        var category = await SeedCategoryAsync(admin.Id, "Gone");

        // Act
        var response = await DeleteAllAsync(client, new { adminPassword = "not-the-account-password" });

        // Assert
        response.StatusCode.ShouldBe(HttpStatusCode.OK);
        var body = await response.Content.ReadFromJsonAsync<DeleteAllCategoriesResponse>();
        body!.DeletedCount.ShouldBe(1);
        DbContext.ChangeTracker.Clear();
        (await DbContext.Categories.AsNoTracking().SingleAsync(item => item.Id == category.Id)).DeletedAt.ShouldNotBeNull();
    }

    [Fact(DisplayName = "When no categories exist, DELETE /api/admin/categories/delete-all returns a zero count.")]
    public async Task DeleteAll_Empty_ReturnsZero()
    {
        // Arrange
        await ResetStateAsync();
        using var client = await ClientFor("delete-all-empty@test.com", "Admin");

        // Act
        var response = await DeleteAllAsync(client, new { adminPassword = "secret" });

        // Assert
        response.StatusCode.ShouldBe(HttpStatusCode.OK);
        var body = await response.Content.ReadFromJsonAsync<DeleteAllCategoriesResponse>();
        body.ShouldNotBeNull();
        body.Success.ShouldBeTrue();
        body.DeletedCount.ShouldBe(0);
        body.Message.ShouldBe("No categories found to delete");
    }

    [Fact(DisplayName = "When models are linked, DELETE /api/admin/categories/delete-all clears the links and skips soft-deleted rows.")]
    public async Task DeleteAll_ClearsLinks_SkipsDeletedRows()
    {
        // Arrange
        await ResetStateAsync();
        var (client, admin) = await AdminClient("delete-all-links@test.com");
        using var _ = client;
        var active = await SeedCategoryAsync(admin.Id, "Active");
        var deletedAt = DateTime.UtcNow.AddMinutes(-5);
        var alreadyDeleted = await SeedCategoryAsync(admin.Id, "Already", deletedAt: deletedAt);
        var model = await SeedModelAsync(admin.Id, active);

        // Act
        var response = await DeleteAllAsync(client, new { adminPassword = "secret" });

        // Assert
        response.StatusCode.ShouldBe(HttpStatusCode.OK);
        var body = await response.Content.ReadFromJsonAsync<DeleteAllCategoriesResponse>();
        body!.DeletedCount.ShouldBe(1);
        DbContext.ChangeTracker.Clear();
        (await DbContext.Categories.AsNoTracking().SingleAsync(item => item.Id == active.Id)).DeletedAt.ShouldNotBeNull();
        var skipped = await DbContext.Categories.AsNoTracking().SingleAsync(item => item.Id == alreadyDeleted.Id);
        skipped.DeletedAt.ShouldNotBeNull();
        skipped.DeletedAt!.Value.ShouldBeLessThan(DateTime.UtcNow.AddMinutes(-1));
        var reloaded = await DbContext.Models.AsNoTracking().Include(item => item.Categories).SingleAsync(item => item.Id == model.Id);
        reloaded.Categories.ShouldBeEmpty();
    }
}
