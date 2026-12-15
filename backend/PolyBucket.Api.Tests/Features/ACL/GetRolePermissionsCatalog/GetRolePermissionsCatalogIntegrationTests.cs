using System.Net;
using System.Net.Http.Json;
using PolyBucket.Api.Tests;
using PolyBucket.Api.Tests.Features.ACL;
using Shouldly;
using Xunit;

namespace PolyBucket.Api.Tests.Features.ACL.GetRolePermissionsCatalog;

[Collection("TestCollection")]
public class GetRolePermissionsCatalogIntegrationTests : AclIntegrationTest
{
    public GetRolePermissionsCatalogIntegrationTests(TestCollectionFixture testFixture) : base(testFixture)
    {
    }

    [Fact(DisplayName = "When the caller is anonymous, GET /api/admin/roles/permissions returns Unauthorized.")]
    public async Task GetCatalog_Anonymous_ReturnsUnauthorized()
    {
        // Arrange
        await ResetStateAsync();
        using var client = Factory.CreateClient();

        // Act
        var response = await client.GetAsync("/api/admin/roles/permissions");

        // Assert
        response.StatusCode.ShouldBe(HttpStatusCode.Unauthorized);
    }

    [Fact(DisplayName = "When the caller lacks manage-roles, GET /api/admin/roles/permissions returns Forbidden.")]
    public async Task GetCatalog_User_ReturnsForbidden()
    {
        // Arrange
        await ResetStateAsync();
        using var client = await ClientFor("rolecat-user@test.com", "User");

        // Act
        var response = await client.GetAsync("/api/admin/roles/permissions");

        // Assert
        response.StatusCode.ShouldBe(HttpStatusCode.Forbidden);
    }

    [Fact(DisplayName = "When an admin lists the role catalog, items have names and are ordered.")]
    public async Task GetCatalog_Admin_ReturnsOrderedItems()
    {
        // Arrange
        await ResetStateAsync();
        using var client = await ClientFor("rolecat-admin@test.com", "Admin");

        // Act
        var items = await client.GetFromJsonAsync<List<CatalogItem>>("/api/admin/roles/permissions");

        // Assert
        items.ShouldNotBeNull();
        items.Count.ShouldBeGreaterThan(0);
        items.ShouldAllBe(item => item.Name.Length > 0 && item.Category.Length > 0 && item.Description.Length > 0);
        for (var index = 1; index < items.Count; index++)
        {
            var categoryOrder = string.Compare(items[index - 1].Category, items[index].Category, StringComparison.Ordinal);
            if (categoryOrder == 0)
            {
                string.Compare(items[index - 1].Name, items[index].Name, StringComparison.Ordinal).ShouldBeLessThanOrEqualTo(0);
            }
            else
            {
                categoryOrder.ShouldBeLessThan(0);
            }
        }
    }
}
