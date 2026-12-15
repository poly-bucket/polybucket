using System.Collections.Generic;
using System.Threading;
using System.Threading.Tasks;
using Moq;
using PolyBucket.Api.Features.ACL.GetRolePermissionsCatalog.Domain;
using PolyBucket.Api.Features.ACL.Services;
using Shouldly;
using Xunit;

namespace PolyBucket.Api.Tests.Features.ACL.GetRolePermissionsCatalog.Domain;

public class GetRolePermissionsCatalogServiceTests
{
    [Fact(DisplayName = "When a permission has one segment, the description stays the name and items are ordered.")]
    public async Task GetAllPermissions_OneSegment_KeepsNameAndOrders()
    {
        // Arrange
        var permissions = new Mock<IPermissionService>();
        permissions.Setup(p => p.GetAllPermissionsAsync()).ReturnsAsync(new List<Permission>
        {
            new() { Name = "orphan" },
            new() { Name = "admin.manage.roles" }
        });
        var service = new GetRolePermissionsCatalogService(permissions.Object);

        // Act
        var items = await service.GetAllPermissionsAsync(CancellationToken.None);

        // Assert
        items.Count.ShouldBe(2);
        items[0].Name.ShouldBe("admin.manage.roles");
        items[0].Category.ShouldBe("Administration");
        items[0].Description.ShouldBe("manage admin");
        items[1].Name.ShouldBe("orphan");
        items[1].Category.ShouldBe("Other");
        items[1].Description.ShouldBe("orphan");
    }
}
