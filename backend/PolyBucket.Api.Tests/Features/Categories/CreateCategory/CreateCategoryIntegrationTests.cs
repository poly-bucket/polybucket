using System.Net;
using System.Net.Http.Json;
using Microsoft.EntityFrameworkCore;
using PolyBucket.Api.Features.Categories.CreateCategory.Domain;
using PolyBucket.Api.Tests;
using PolyBucket.Api.Tests.Features.Categories;
using Shouldly;

namespace PolyBucket.Api.Tests.Features.Categories.CreateCategory;

[Collection("TestCollection")]
public class CreateCategoryIntegrationTests : CategoriesIntegrationTest
{
    private const string Url = "/api/admin/categories";

    public CreateCategoryIntegrationTests(TestCollectionFixture testFixture) : base(testFixture)
    {
    }

    [Fact(DisplayName = "When the caller is anonymous, POST /api/admin/categories returns Unauthorized.")]
    public async Task CreateCategory_Anonymous_ReturnsUnauthorized()
    {
        // Arrange
        await ResetStateAsync();
        using var client = Factory.CreateClient();

        // Act
        var response = await client.PostAsJsonAsync(Url, new { name = "Anon" });

        // Assert
        response.StatusCode.ShouldBe(HttpStatusCode.Unauthorized);
    }

    [Fact(DisplayName = "When the caller lacks manage-categories, POST /api/admin/categories returns Forbidden.")]
    public async Task CreateCategory_User_ReturnsForbidden()
    {
        // Arrange
        await ResetStateAsync();
        using var client = await ClientFor("create-user@test.com", "User");

        // Act
        var response = await client.PostAsJsonAsync(Url, new { name = "Denied" });

        // Assert
        response.StatusCode.ShouldBe(HttpStatusCode.Forbidden);
    }

    [Fact(DisplayName = "When an admin creates a category, the row stores the name and the caller.")]
    public async Task CreateCategory_Admin_PersistsCategory()
    {
        // Arrange
        await ResetStateAsync();
        var (client, admin) = await AdminClient("create-admin@test.com");
        using var _ = client;

        // Act
        var response = await client.PostAsJsonAsync(Url, new { name = "Tools" });

        // Assert
        response.StatusCode.ShouldBe(HttpStatusCode.Created);
        var body = await response.Content.ReadFromJsonAsync<CreateCategoryResponse>();
        body.ShouldNotBeNull();
        body.Name.ShouldBe("Tools");
        DbContext.ChangeTracker.Clear();
        var row = await DbContext.Categories.AsNoTracking().SingleAsync(category => category.Id == body.Id);
        row.Name.ShouldBe("Tools");
        row.CreatedById.ShouldBe(admin.Id);
    }

    [Fact(DisplayName = "When the extra role has manage-categories, POST /api/admin/categories returns Created.")]
    public async Task CreateCategory_ExtraRole_ReturnsCreated()
    {
        // Arrange
        await ResetStateAsync();
        using var client = await ClientWithCategoryPermission("create-extra@test.com");

        // Act
        var response = await client.PostAsJsonAsync(Url, new { name = "Extra" });

        // Assert
        response.StatusCode.ShouldBe(HttpStatusCode.Created);
        DbContext.ChangeTracker.Clear();
        (await DbContext.Categories.AsNoTracking().AnyAsync(category => category.Name == "Extra")).ShouldBeTrue();
    }

    [Fact(DisplayName = "When the name is missing, empty, or longer than 100 characters, POST /api/admin/categories returns BadRequest.")]
    public async Task CreateCategory_InvalidName_ReturnsBadRequest()
    {
        // Arrange
        await ResetStateAsync();
        using var client = await ClientFor("create-bad@test.com", "Admin");

        // Act
        var missing = await client.PostAsJsonAsync(Url, new { });
        var empty = await client.PostAsJsonAsync(Url, new { name = "" });
        var longName = await client.PostAsJsonAsync(Url, new { name = new string('N', 101) });

        // Assert
        missing.StatusCode.ShouldBe(HttpStatusCode.BadRequest);
        empty.StatusCode.ShouldBe(HttpStatusCode.BadRequest);
        longName.StatusCode.ShouldBe(HttpStatusCode.BadRequest);
        DbContext.ChangeTracker.Clear();
        (await DbContext.Categories.CountAsync()).ShouldBe(0);
    }

    [Fact(DisplayName = "When the name length is 1 or 100, POST /api/admin/categories returns Created.")]
    public async Task CreateCategory_NameLengthBounds_ReturnCreated()
    {
        // Arrange
        await ResetStateAsync();
        using var client = await ClientFor("create-bounds@test.com", "Admin");
        var longName = new string('B', 100);

        // Act
        var shortName = await client.PostAsJsonAsync(Url, new { name = "A" });
        var maxName = await client.PostAsJsonAsync(Url, new { name = longName });

        // Assert
        shortName.StatusCode.ShouldBe(HttpStatusCode.Created);
        maxName.StatusCode.ShouldBe(HttpStatusCode.Created);
        DbContext.ChangeTracker.Clear();
        (await DbContext.Categories.AsNoTracking().AnyAsync(category => category.Name == "A")).ShouldBeTrue();
        (await DbContext.Categories.AsNoTracking().AnyAsync(category => category.Name == longName)).ShouldBeTrue();
    }

    [Fact(DisplayName = "When the name differs only by letter case, POST /api/admin/categories returns BadRequest.")]
    public async Task CreateCategory_DifferentCase_ReturnsBadRequest()
    {
        // Arrange
        await ResetStateAsync();
        using var client = await ClientFor("create-case@test.com", "Admin");
        var first = await client.PostAsJsonAsync(Url, new { name = "Tools" });
        first.StatusCode.ShouldBe(HttpStatusCode.Created);

        // Act
        var response = await client.PostAsJsonAsync(Url, new { name = "tools" });

        // Assert
        response.StatusCode.ShouldBe(HttpStatusCode.BadRequest);
        (await response.Content.ReadAsStringAsync()).ShouldContain("already exists");
        DbContext.ChangeTracker.Clear();
        (await DbContext.Categories.AsNoTracking().CountAsync(category => category.Name.ToLower() == "tools")).ShouldBe(1);
    }

    [Fact(DisplayName = "When a soft-deleted category has the name, POST /api/admin/categories creates a new row.")]
    public async Task CreateCategory_SoftDeletedName_CreatesAgain()
    {
        // Arrange
        await ResetStateAsync();
        var (client, admin) = await AdminClient("create-reuse@test.com");
        using var _ = client;
        var first = await client.PostAsJsonAsync(Url, new { name = "Reuse" });
        first.StatusCode.ShouldBe(HttpStatusCode.Created);
        var created = await first.Content.ReadFromJsonAsync<CreateCategoryResponse>();
        DbContext.ChangeTracker.Clear();
        var row = await DbContext.Categories.SingleAsync(category => category.Id == created!.Id);
        row.DeletedAt = DateTime.UtcNow;
        row.DeletedById = admin.Id;
        await DbContext.SaveChangesAsync();

        // Act
        var response = await client.PostAsJsonAsync(Url, new { name = "Reuse" });

        // Assert
        response.StatusCode.ShouldBe(HttpStatusCode.Created);
        DbContext.ChangeTracker.Clear();
        var rows = await DbContext.Categories.AsNoTracking().Where(category => category.Name == "Reuse").ToListAsync();
        rows.Count.ShouldBe(2);
        rows.Count(category => category.DeletedAt == null).ShouldBe(1);
    }

    [Fact(DisplayName = "When the name is padded, POST /api/admin/categories stores the trimmed name.")]
    public async Task CreateCategory_PaddedDuplicate_StoresTrimmedName()
    {
        // Arrange
        await ResetStateAsync();
        using var client = await ClientFor("create-pad@test.com", "Admin");
        var first = await client.PostAsJsonAsync(Url, new { name = "Tools" });
        first.StatusCode.ShouldBe(HttpStatusCode.Created);

        // Act
        var response = await client.PostAsJsonAsync(Url, new { name = " Tools " });

        // Assert
        response.StatusCode.ShouldBe(HttpStatusCode.Created);
        var body = await response.Content.ReadFromJsonAsync<CreateCategoryResponse>();
        body.ShouldNotBeNull();
        body.Name.ShouldBe("Tools");
        DbContext.ChangeTracker.Clear();
        (await DbContext.Categories.AsNoTracking().CountAsync(category => category.Name == "Tools")).ShouldBe(2);
    }
}
