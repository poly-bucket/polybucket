using System.Net;
using System.Net.Http.Json;
using PolyBucket.Api.Features.ACL.Domain;
using PolyBucket.Api.Tests;
using PolyBucket.Api.Tests.Features.ACL;
using Shouldly;
using Xunit;

namespace PolyBucket.Api.Tests.Features.ACL.GetUserPermissionCatalog;

[Collection("TestCollection")]
public class GetUserPermissionCatalogIntegrationTests : AclIntegrationTest
{
    public GetUserPermissionCatalogIntegrationTests(TestCollectionFixture testFixture) : base(testFixture)
    {
    }

    [Fact(DisplayName = "When the caller is anonymous, GET /api/admin/user-permissions/permissions returns Unauthorized.")]
    public async Task GetCatalog_Anonymous_ReturnsUnauthorized()
    {
        // Arrange
        await ResetStateAsync();
        using var client = Factory.CreateClient();

        // Act
        var response = await client.GetAsync("/api/admin/user-permissions/permissions");

        // Assert
        response.StatusCode.ShouldBe(HttpStatusCode.Unauthorized);
    }

    [Fact(DisplayName = "When the caller lacks view-user-details, GET /api/admin/user-permissions/permissions returns Forbidden.")]
    public async Task GetCatalog_User_ReturnsForbidden()
    {
        // Arrange
        await ResetStateAsync();
        using var client = await ClientFor("usercat-user@test.com", "User");

        // Act
        var response = await client.GetAsync("/api/admin/user-permissions/permissions");

        // Assert
        response.StatusCode.ShouldBe(HttpStatusCode.Forbidden);
    }

    [Fact(DisplayName = "When an admin lists the user catalog, an admin permission uses the administration category.")]
    public async Task GetCatalog_Admin_ReturnsAdministrationCategory()
    {
        // Arrange
        await ResetStateAsync();
        using var client = await ClientFor("usercat-admin@test.com", "Admin");

        // Act
        var items = await client.GetFromJsonAsync<List<CatalogItem>>("/api/admin/user-permissions/permissions");

        // Assert
        items.ShouldNotBeNull();
        var admin = items.Single(item => item.Name == PermissionConstants.ADMIN_MANAGE_ROLES);
        admin.Category.ShouldBe(PermissionConstants.Categories.ADMINISTRATION);
    }
}
