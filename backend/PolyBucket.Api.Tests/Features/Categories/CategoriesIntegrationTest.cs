using System.Net.Http.Headers;
using System.Net.Http.Json;
using PolyBucket.Api.Features.ACL.Domain;
using PolyBucket.Api.Tests;
using PolyBucket.Api.Tests.Features.ACL;

namespace PolyBucket.Api.Tests.Features.Categories;

public abstract class CategoriesIntegrationTest : BaseIntegrationTest
{
    protected const string Password = "TestPassword123!";

    protected CategoriesIntegrationTest(TestCollectionFixture testFixture) : base(testFixture)
    {
    }

    protected async Task<HttpClient> ClientFor(string email, string roleName)
    {
        var user = await CreateTestUser(email, Password);
        var role = await AclIntegrationUsers.RequireRole(DbContext, roleName);
        await AclIntegrationUsers.SetPrimaryRole(DbContext, user.Id, role.Id);
        return await AuthorizedClient(email);
    }

    protected async Task<(HttpClient Client, User User)> AdminClient(string email)
    {
        var user = await CreateTestUser(email, Password);
        var role = await AclIntegrationUsers.RequireRole(DbContext, "Admin");
        await AclIntegrationUsers.SetPrimaryRole(DbContext, user.Id, role.Id);
        return (await AuthorizedClient(email), user);
    }

    protected async Task<HttpClient> ClientWithCategoryPermission(string email)
    {
        var user = await CreateTestUser(email, Password);
        var role = await AclIntegrationUsers.AddRole(DbContext, ($"Cat{Guid.NewGuid():N}")[..12], 40);
        await AclIntegrationUsers.Grant(DbContext, role.Id, PermissionConstants.ADMIN_MANAGE_CATEGORIES);
        await AclIntegrationUsers.SetPrimaryRole(DbContext, user.Id, role.Id);
        return await AuthorizedClient(email);
    }

    protected async Task<Category> SeedCategoryAsync(
        Guid createdById,
        string name,
        string description = "",
        string icon = "",
        string color = "",
        DateTime? deletedAt = null)
    {
        var category = new Category
        {
            Id = Guid.NewGuid(),
            Name = name,
            Description = description,
            Icon = icon,
            Color = color,
            CreatedById = createdById,
            UpdatedById = createdById,
            CreatedAt = DateTime.UtcNow,
            UpdatedAt = DateTime.UtcNow,
            DeletedAt = deletedAt,
            DeletedById = deletedAt == null ? null : createdById
        };
        DbContext.Categories.Add(category);
        await DbContext.SaveChangesAsync();
        return category;
    }

    protected async Task<Model> SeedModelAsync(Guid authorId, Category category, DateTime? deletedAt = null)
    {
        var model = new Model
        {
            Id = Guid.NewGuid(),
            Name = "Linked model",
            Description = "Linked",
            AuthorId = authorId,
            CreatedAt = DateTime.UtcNow,
            UpdatedAt = DateTime.UtcNow,
            DeletedAt = deletedAt,
            Categories = new List<Category> { category }
        };
        DbContext.Models.Add(model);
        await DbContext.SaveChangesAsync();
        return model;
    }

    protected static Task<HttpResponseMessage> DeleteAllAsync(HttpClient client, object body)
    {
        var request = new HttpRequestMessage(HttpMethod.Delete, "/api/admin/categories/delete-all")
        {
            Content = JsonContent.Create(body)
        };
        return client.SendAsync(request);
    }

    private async Task<HttpClient> AuthorizedClient(string email)
    {
        var client = Factory.CreateClient();
        var token = await GetAuthTokenWithClient(client, email, Password);
        client.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue("Bearer", token);
        return client;
    }
}
