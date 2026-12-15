using PolyBucket.Api.Features.ACL.Domain;
using PolyBucket.Api.Features.ACL.GetUserPermissionCatalog.Domain;
using Shouldly;
using Xunit;

namespace PolyBucket.Api.Tests.Features.ACL.GetUserPermissionCatalog.Domain;

public class GetUserPermissionCatalogServiceTests
{
    [Fact(DisplayName = "When constants are listed, the catalog maps category, description, and order.")]
    public void GetAllPermissions_MapsCategoryDescriptionAndOrder()
    {
        // Arrange
        var service = new GetUserPermissionCatalogService();

        // Act
        var items = service.GetAllPermissions();

        // Assert
        var admin = items.Single(item => item.Name == PermissionConstants.ADMIN_MANAGE_ROLES);
        admin.Category.ShouldBe(PermissionConstants.Categories.ADMINISTRATION);
        admin.Description.ShouldBe("Allows user to manage roles");

        var other = items.Single(item => item.Name == PermissionConstants.Categories.ADMINISTRATION);
        other.Category.ShouldBe("Other");
        other.Description.ShouldBe($"Permission: {PermissionConstants.Categories.ADMINISTRATION}");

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
