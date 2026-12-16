using System.Net;
using System.Net.Http.Json;
using PolyBucket.Api.Features.Categories.GetCategoryById.Http;
using PolyBucket.Api.Tests;
using PolyBucket.Api.Tests.Features.Categories;
using Shouldly;

namespace PolyBucket.Api.Tests.Features.Categories.GetCategoryById;

[Collection("TestCollection")]
public class GetCategoryByIdIntegrationTests : CategoriesIntegrationTest
{
    public GetCategoryByIdIntegrationTests(TestCollectionFixture testFixture) : base(testFixture)
    {
    }

    [Fact(DisplayName = "When the caller is anonymous, GET /api/admin/categories/{id} returns Unauthorized.")]
    public async Task GetCategoryById_Anonymous_ReturnsUnauthorized()
    {
        // Arrange
        await ResetStateAsync();
        using var client = Factory.CreateClient();

        // Act
        var response = await client.GetAsync($"/api/admin/categories/{Guid.NewGuid()}");

        // Assert
        response.StatusCode.ShouldBe(HttpStatusCode.Unauthorized);
    }

    [Fact(DisplayName = "When the caller lacks manage-categories, GET /api/admin/categories/{id} returns Forbidden.")]
    public async Task GetCategoryById_User_ReturnsForbidden()
    {
        // Arrange
        await ResetStateAsync();
        using var client = await ClientFor("get-user@test.com", "User");

        // Act
        var response = await client.GetAsync($"/api/admin/categories/{Guid.NewGuid()}");

        // Assert
        response.StatusCode.ShouldBe(HttpStatusCode.Forbidden);
    }

    [Fact(DisplayName = "When an admin gets a category, the response includes the stored fields.")]
    public async Task GetCategoryById_Admin_ReturnsFields()
    {
        // Arrange
        await ResetStateAsync();
        var (client, admin) = await AdminClient("get-admin@test.com");
        using var _ = client;
        var category = await SeedCategoryAsync(admin.Id, "Tools", "Hand tools", "cube", "#abc");

        // Act
        var response = await client.GetAsync($"/api/admin/categories/{category.Id}");

        // Assert
        response.StatusCode.ShouldBe(HttpStatusCode.OK);
        var body = await response.Content.ReadFromJsonAsync<GetCategoryByIdResponseDto>();
        body.ShouldNotBeNull();
        body.Name.ShouldBe("Tools");
        body.Description.ShouldBe("Hand tools");
        body.Icon.ShouldBe("cube");
        body.Color.ShouldBe("#abc");
        body.CreatedById.ShouldBe(admin.Id);
    }

    [Fact(DisplayName = "When the extra role has manage-categories, GET /api/admin/categories/{id} returns Ok.")]
    public async Task GetCategoryById_ExtraRole_ReturnsOk()
    {
        // Arrange
        await ResetStateAsync();
        var user = await CreateTestUser("get-extra-owner@test.com", Password);
        var category = await SeedCategoryAsync(user.Id, "Extra");
        using var client = await ClientWithCategoryPermission("get-extra@test.com");

        // Act
        var response = await client.GetAsync($"/api/admin/categories/{category.Id}");

        // Assert
        response.StatusCode.ShouldBe(HttpStatusCode.OK);
    }

    [Fact(DisplayName = "When the id is unknown, GET /api/admin/categories/{id} returns NotFound.")]
    public async Task GetCategoryById_Unknown_ReturnsNotFound()
    {
        // Arrange
        await ResetStateAsync();
        using var client = await ClientFor("get-missing@test.com", "Admin");

        // Act
        var response = await client.GetAsync($"/api/admin/categories/{Guid.NewGuid()}");

        // Assert
        response.StatusCode.ShouldBe(HttpStatusCode.NotFound);
    }

    [Fact(DisplayName = "When the category is soft-deleted, GET /api/admin/categories/{id} returns NotFound.")]
    public async Task GetCategoryById_SoftDeleted_ReturnsNotFound()
    {
        // Arrange
        await ResetStateAsync();
        var (client, admin) = await AdminClient("get-deleted@test.com");
        using var _ = client;
        var category = await SeedCategoryAsync(admin.Id, "Gone", deletedAt: DateTime.UtcNow);

        // Act
        var response = await client.GetAsync($"/api/admin/categories/{category.Id}");

        // Assert
        response.StatusCode.ShouldBe(HttpStatusCode.NotFound);
    }

    [Fact(DisplayName = "When the id is not a guid, GET /api/admin/categories/{id} returns BadRequest.")]
    public async Task GetCategoryById_MalformedId_ReturnsBadRequest()
    {
        // Arrange
        await ResetStateAsync();
        using var client = await ClientFor("get-bad@test.com", "Admin");

        // Act
        var response = await client.GetAsync("/api/admin/categories/not-a-guid");

        // Assert
        response.StatusCode.ShouldBe(HttpStatusCode.BadRequest);
    }
}
