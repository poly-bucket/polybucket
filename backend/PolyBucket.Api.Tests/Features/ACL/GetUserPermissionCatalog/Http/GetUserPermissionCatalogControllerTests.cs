using System.Collections.Generic;
using Microsoft.AspNetCore.Mvc;
using Moq;
using PolyBucket.Api.Features.ACL.GetRolePermissionsCatalog.Http;
using PolyBucket.Api.Features.ACL.GetUserPermissionCatalog.Domain;
using PolyBucket.Api.Features.ACL.GetUserPermissionCatalog.Http;
using Shouldly;
using Xunit;

namespace PolyBucket.Api.Tests.Features.ACL.GetUserPermissionCatalog.Http;

public class GetUserPermissionCatalogControllerTests
{
    [Fact(DisplayName = "When the catalog is requested, GetAllPermissions returns the service list.")]
    public void GetAllPermissions_ReturnsOk()
    {
        // Arrange
        var items = new List<PermissionCatalogItemDto> { new() { Name = "admin.manage_roles", Category = "Administration" } };
        var service = new Mock<IGetUserPermissionCatalogService>();
        service.Setup(s => s.GetAllPermissions()).Returns(items);
        var controller = new GetUserPermissionCatalogController(service.Object);

        // Act
        var result = controller.GetAllPermissions();

        // Assert
        var ok = result.Result.ShouldBeOfType<OkObjectResult>();
        var list = ok.Value.ShouldBeOfType<List<PermissionCatalogItemDto>>();
        list.Count.ShouldBe(1);
        list[0].Name.ShouldBe("admin.manage_roles");
    }
}
