using System.Net;
using System.Net.Http.Json;
using Microsoft.EntityFrameworkCore;
using PolyBucket.Api.Features.Categories.GetCategories.Domain;
using PolyBucket.Api.Tests;
using PolyBucket.Api.Tests.Features.Categories;
using Shouldly;

namespace PolyBucket.Api.Tests.Features.Categories.GetCategories;

[Collection("TestCollection")]
public class GetCategoriesIntegrationTests : CategoriesIntegrationTest
{
    private const string Url = "/api/admin/categories";

    public GetCategoriesIntegrationTests(TestCollectionFixture testFixture) : base(testFixture)
    {
    }

    [Fact(DisplayName = "When the caller is anonymous, GET /api/admin/categories returns Unauthorized.")]
    public async Task GetCategories_Anonymous_ReturnsUnauthorized()
    {
        // Arrange
        await ResetStateAsync();
        using var client = Factory.CreateClient();

        // Act
        var response = await client.GetAsync(Url);

        // Assert
        response.StatusCode.ShouldBe(HttpStatusCode.Unauthorized);
    }

    [Fact(DisplayName = "When the caller lacks manage-categories, GET /api/admin/categories returns Forbidden.")]
    public async Task GetCategories_User_ReturnsForbidden()
    {
        // Arrange
        await ResetStateAsync();
        using var client = await ClientFor("list-user@test.com", "User");

        // Act
        var response = await client.GetAsync(Url);

        // Assert
        response.StatusCode.ShouldBe(HttpStatusCode.Forbidden);
    }

    [Fact(DisplayName = "When an admin lists categories, the rows are ordered and include the creator.")]
    public async Task GetCategories_Admin_ReturnsOrderedCreators()
    {
        // Arrange
        await ResetStateAsync();
        var (client, admin) = await AdminClient("list-admin@test.com");
        using var _ = client;
        (await client.PostAsJsonAsync(Url, new { name = "Zulu" })).StatusCode.ShouldBe(HttpStatusCode.Created);
        (await client.PostAsJsonAsync(Url, new { name = "Alpha" })).StatusCode.ShouldBe(HttpStatusCode.Created);

        // Act
        var response = await client.GetAsync(Url);

        // Assert
        response.StatusCode.ShouldBe(HttpStatusCode.OK);
        var body = await response.Content.ReadFromJsonAsync<GetCategoriesResponse>();
        body.ShouldNotBeNull();
        body.TotalCount.ShouldBe(2);
        body.Categories.Select(category => category.Name).ShouldBe(["Alpha", "Zulu"]);
        body.Categories.ShouldAllBe(category => category.CreatedByUsername == admin.Username && category.CreatedByEmail == admin.Email);
    }

    [Fact(DisplayName = "When the extra role has manage-categories, GET /api/admin/categories returns Ok.")]
    public async Task GetCategories_ExtraRole_ReturnsOk()
    {
        // Arrange
        await ResetStateAsync();
        using var client = await ClientWithCategoryPermission("list-extra@test.com");

        // Act
        var response = await client.GetAsync(Url);

        // Assert
        response.StatusCode.ShouldBe(HttpStatusCode.OK);
    }

    [Fact(DisplayName = "When page or page size is outside the allowed range, GET /api/admin/categories returns BadRequest.")]
    public async Task GetCategories_InvalidPaging_ReturnsBadRequest()
    {
        // Arrange
        await ResetStateAsync();
        using var client = await ClientFor("list-page@test.com", "Admin");

        // Act
        var page = await client.GetAsync($"{Url}?page=0&pageSize=20");
        var zero = await client.GetAsync($"{Url}?page=1&pageSize=0");
        var large = await client.GetAsync($"{Url}?page=1&pageSize=101");

        // Assert
        page.StatusCode.ShouldBe(HttpStatusCode.BadRequest);
        zero.StatusCode.ShouldBe(HttpStatusCode.BadRequest);
        large.StatusCode.ShouldBe(HttpStatusCode.BadRequest);
    }

    [Fact(DisplayName = "When page size is 1 or 100, GET /api/admin/categories returns Ok.")]
    public async Task GetCategories_PageSizeBounds_ReturnOk()
    {
        // Arrange
        await ResetStateAsync();
        using var client = await ClientFor("list-bounds@test.com", "Admin");
        (await client.PostAsJsonAsync(Url, new { name = "Only" })).StatusCode.ShouldBe(HttpStatusCode.Created);

        // Act
        var small = await client.GetAsync($"{Url}?page=1&pageSize=1");
        var large = await client.GetAsync($"{Url}?page=1&pageSize=100");

        // Assert
        small.StatusCode.ShouldBe(HttpStatusCode.OK);
        large.StatusCode.ShouldBe(HttpStatusCode.OK);
        var smallBody = await small.Content.ReadFromJsonAsync<GetCategoriesResponse>();
        var largeBody = await large.Content.ReadFromJsonAsync<GetCategoriesResponse>();
        smallBody!.Categories.Count.ShouldBe(1);
        smallBody.PageSize.ShouldBe(1);
        largeBody!.PageSize.ShouldBe(100);
        largeBody.TotalCount.ShouldBe(1);
    }

    [Fact(DisplayName = "When the page is past the last page, GET /api/admin/categories returns an empty list and the total.")]
    public async Task GetCategories_PagePastEnd_ReturnsEmpty()
    {
        // Arrange
        await ResetStateAsync();
        using var client = await ClientFor("list-past@test.com", "Admin");
        (await client.PostAsJsonAsync(Url, new { name = "Only" })).StatusCode.ShouldBe(HttpStatusCode.Created);

        // Act
        var response = await client.GetAsync($"{Url}?page=2&pageSize=20");

        // Assert
        response.StatusCode.ShouldBe(HttpStatusCode.OK);
        var body = await response.Content.ReadFromJsonAsync<GetCategoriesResponse>();
        body.ShouldNotBeNull();
        body.Categories.ShouldBeEmpty();
        body.TotalCount.ShouldBe(1);
        body.Page.ShouldBe(2);
    }

    [Fact(DisplayName = "When the search term has a different case, GET /api/admin/categories matches the substring. Whitespace returns every row.")]
    public async Task GetCategories_Search_IsCaseInsensitive()
    {
        // Arrange
        await ResetStateAsync();
        using var client = await ClientFor("list-search@test.com", "Admin");
        (await client.PostAsJsonAsync(Url, new { name = "Widget Tools" })).StatusCode.ShouldBe(HttpStatusCode.Created);
        (await client.PostAsJsonAsync(Url, new { name = "Other" })).StatusCode.ShouldBe(HttpStatusCode.Created);

        // Act
        var match = await client.GetAsync($"{Url}?searchTerm=TOOLS");
        var whitespace = await client.GetAsync($"{Url}?searchTerm=%20%20%20");

        // Assert
        match.StatusCode.ShouldBe(HttpStatusCode.OK);
        var matched = await match.Content.ReadFromJsonAsync<GetCategoriesResponse>();
        matched!.TotalCount.ShouldBe(1);
        matched.Categories.Single().Name.ShouldBe("Widget Tools");
        whitespace.StatusCode.ShouldBe(HttpStatusCode.OK);
        var all = await whitespace.Content.ReadFromJsonAsync<GetCategoriesResponse>();
        all!.TotalCount.ShouldBe(2);
    }

    [Fact(DisplayName = "When a category is soft-deleted, GET /api/admin/categories omits it.")]
    public async Task GetCategories_SoftDeleted_IsOmitted()
    {
        // Arrange
        await ResetStateAsync();
        var (client, admin) = await AdminClient("list-deleted@test.com");
        using var _ = client;
        await SeedCategoryAsync(admin.Id, "Kept");
        await SeedCategoryAsync(admin.Id, "Gone", deletedAt: DateTime.UtcNow);

        // Act
        var response = await client.GetAsync(Url);

        // Assert
        response.StatusCode.ShouldBe(HttpStatusCode.OK);
        var body = await response.Content.ReadFromJsonAsync<GetCategoriesResponse>();
        body!.TotalCount.ShouldBe(1);
        body.Categories.Single().Name.ShouldBe("Kept");
    }

    [Fact(DisplayName = "When the creator is missing, GET /api/admin/categories returns Unknown.")]
    public async Task GetCategories_MissingCreator_ReturnsUnknown()
    {
        // Arrange
        await ResetStateAsync();
        using var client = await ClientFor("list-unknown@test.com", "Admin");
        await SeedCategoryAsync(Guid.NewGuid(), "Orphan");

        // Act
        var response = await client.GetAsync(Url);

        // Assert
        response.StatusCode.ShouldBe(HttpStatusCode.OK);
        var body = await response.Content.ReadFromJsonAsync<GetCategoriesResponse>();
        var row = body!.Categories.Single();
        row.CreatedByUsername.ShouldBe("Unknown");
        row.CreatedByEmail.ShouldBe(string.Empty);
    }
}
