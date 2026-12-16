using System.Net;
using System.Net.Http.Json;
using System.Text;
using Microsoft.EntityFrameworkCore;
using PolyBucket.Api.Features.Categories.DeleteCategories.Domain;
using PolyBucket.Api.Tests;
using PolyBucket.Api.Tests.Features.Categories;
using Shouldly;

namespace PolyBucket.Api.Tests.Features.Categories.DeleteCategories;

[Collection("TestCollection")]
public class DeleteCategoriesIntegrationTests : CategoriesIntegrationTest
{
    private const string Url = "/api/admin/categories/bulk-delete";

    public DeleteCategoriesIntegrationTests(TestCollectionFixture testFixture) : base(testFixture)
    {
    }

    [Fact(DisplayName = "When the caller is anonymous, POST /api/admin/categories/bulk-delete returns Unauthorized.")]
    public async Task DeleteCategories_Anonymous_ReturnsUnauthorized()
    {
        // Arrange
        await ResetStateAsync();
        using var client = Factory.CreateClient();

        // Act
        var response = await client.PostAsJsonAsync(Url, new { ids = new[] { Guid.NewGuid() } });

        // Assert
        response.StatusCode.ShouldBe(HttpStatusCode.Unauthorized);
    }

    [Fact(DisplayName = "When the caller lacks manage-categories, POST /api/admin/categories/bulk-delete returns Forbidden.")]
    public async Task DeleteCategories_User_ReturnsForbidden()
    {
        // Arrange
        await ResetStateAsync();
        using var client = await ClientFor("bulk-user@test.com", "User");

        // Act
        var response = await client.PostAsJsonAsync(Url, new { ids = new[] { Guid.NewGuid() } });

        // Assert
        response.StatusCode.ShouldBe(HttpStatusCode.Forbidden);
    }

    [Fact(DisplayName = "When an admin deletes several categories, each row is soft-deleted.")]
    public async Task DeleteCategories_Admin_SoftDeletesEach()
    {
        // Arrange
        await ResetStateAsync();
        var (client, admin) = await AdminClient("bulk-admin@test.com");
        using var _ = client;
        var first = await SeedCategoryAsync(admin.Id, "One");
        var second = await SeedCategoryAsync(admin.Id, "Two");

        // Act
        var response = await client.PostAsJsonAsync(Url, new { ids = new[] { first.Id, second.Id } });

        // Assert
        response.StatusCode.ShouldBe(HttpStatusCode.OK);
        var body = await response.Content.ReadFromJsonAsync<DeleteCategoriesResponse>();
        body.ShouldNotBeNull();
        body.DeletedCount.ShouldBe(2);
        body.FailedCount.ShouldBe(0);
        DbContext.ChangeTracker.Clear();
        var rows = await DbContext.Categories.AsNoTracking().Where(category => category.Id == first.Id || category.Id == second.Id).ToListAsync();
        rows.Count.ShouldBe(2);
        rows.ShouldAllBe(category => category.DeletedAt != null && category.DeletedById == admin.Id);
    }

    [Fact(DisplayName = "When the extra role has manage-categories, POST /api/admin/categories/bulk-delete returns Ok.")]
    public async Task DeleteCategories_ExtraRole_ReturnsOk()
    {
        // Arrange
        await ResetStateAsync();
        var owner = await CreateTestUser("bulk-extra-owner@test.com", Password);
        var category = await SeedCategoryAsync(owner.Id, "Extra");
        using var client = await ClientWithCategoryPermission("bulk-extra@test.com");

        // Act
        var response = await client.PostAsJsonAsync(Url, new { ids = new[] { category.Id } });

        // Assert
        response.StatusCode.ShouldBe(HttpStatusCode.OK);
        DbContext.ChangeTracker.Clear();
        (await DbContext.Categories.AsNoTracking().SingleAsync(item => item.Id == category.Id)).DeletedAt.ShouldNotBeNull();
    }

    [Fact(DisplayName = "When the id list is empty or the body is null, POST /api/admin/categories/bulk-delete returns BadRequest.")]
    public async Task DeleteCategories_EmptyOrNull_ReturnsBadRequest()
    {
        // Arrange
        await ResetStateAsync();
        using var client = await ClientFor("bulk-empty@test.com", "Admin");
        var nullBody = new HttpRequestMessage(HttpMethod.Post, Url)
        {
            Content = new StringContent("null", Encoding.UTF8, "application/json")
        };

        // Act
        var empty = await client.PostAsJsonAsync(Url, new { ids = Array.Empty<Guid>() });
        var missing = await client.SendAsync(nullBody);

        // Assert
        empty.StatusCode.ShouldBe(HttpStatusCode.BadRequest);
        missing.StatusCode.ShouldBe(HttpStatusCode.BadRequest);
    }

    [Fact(DisplayName = "When the same id is repeated, POST /api/admin/categories/bulk-delete deletes one row.")]
    public async Task DeleteCategories_DuplicateIds_DeletesOnce()
    {
        // Arrange
        await ResetStateAsync();
        var (client, admin) = await AdminClient("bulk-dup@test.com");
        using var _ = client;
        var category = await SeedCategoryAsync(admin.Id, "Once");

        // Act
        var response = await client.PostAsJsonAsync(Url, new { ids = new[] { category.Id, category.Id } });

        // Assert
        response.StatusCode.ShouldBe(HttpStatusCode.OK);
        var body = await response.Content.ReadFromJsonAsync<DeleteCategoriesResponse>();
        body!.DeletedCount.ShouldBe(1);
        body.FailedCount.ShouldBe(0);
        DbContext.ChangeTracker.Clear();
        (await DbContext.Categories.AsNoTracking().SingleAsync(item => item.Id == category.Id)).DeletedAt.ShouldNotBeNull();
    }

    [Fact(DisplayName = "When the batch mixes a live id, an unknown id, and an in-use id, POST /api/admin/categories/bulk-delete reports both counts.")]
    public async Task DeleteCategories_MixedIds_ReportsPartialFailure()
    {
        // Arrange
        await ResetStateAsync();
        var (client, admin) = await AdminClient("bulk-mix@test.com");
        using var _ = client;
        var live = await SeedCategoryAsync(admin.Id, "Live");
        var used = await SeedCategoryAsync(admin.Id, "Used");
        await SeedModelAsync(admin.Id, used);

        // Act
        var response = await client.PostAsJsonAsync(Url, new { ids = new[] { live.Id, Guid.NewGuid(), used.Id } });

        // Assert
        response.StatusCode.ShouldBe(HttpStatusCode.OK);
        var body = await response.Content.ReadFromJsonAsync<DeleteCategoriesResponse>();
        body!.DeletedCount.ShouldBe(1);
        body.FailedCount.ShouldBe(2);
        DbContext.ChangeTracker.Clear();
        (await DbContext.Categories.AsNoTracking().SingleAsync(item => item.Id == live.Id)).DeletedAt.ShouldNotBeNull();
        (await DbContext.Categories.AsNoTracking().SingleAsync(item => item.Id == used.Id)).DeletedAt.ShouldBeNull();
    }
}
