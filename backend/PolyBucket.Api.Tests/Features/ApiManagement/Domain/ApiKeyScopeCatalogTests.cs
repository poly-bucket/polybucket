using PolyBucket.Api.Features.ACL.Domain;
using PolyBucket.Api.Features.ApiManagement.Domain;
using Shouldly;
using Xunit;

namespace PolyBucket.Api.Tests.Features.ApiManagement.Domain;

public class ApiKeyScopeCatalogTests
{
    [Fact(DisplayName = "When the scope id is unknown, TryGet returns false.")]
    public void TryGet_Unknown_ReturnsFalse()
    {
        // Arrange
        // Act
        var found = ApiKeyScopeCatalog.TryGet("not.real", out var definition);

        // Assert
        found.ShouldBeFalse();
        definition.ShouldBeNull();
    }

    [Fact(DisplayName = "When scopes expand, permissions include API read access.")]
    public void ExpandPermissions_IncludesApiRead()
    {
        // Arrange
        // Act
        var permissions = ApiKeyScopeCatalog.ExpandPermissions(["catalog.read"]);

        // Assert
        permissions.ShouldContain(PermissionConstants.API_READ_ACCESS);
        permissions.ShouldContain(PermissionConstants.MODEL_VIEW_PUBLIC);
    }
}