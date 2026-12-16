using System.Security.Claims;
using Moq;
using PolyBucket.Api.Features.ACL.Domain;
using PolyBucket.Api.Features.ACL.Services;
using PolyBucket.Api.Features.Categories.GetCategories.Domain;
using PolyBucket.Api.Features.Categories.GetCategories.Repository;
using Shouldly;

namespace PolyBucket.Api.Tests.Features.Categories.GetCategories.Domain;

public class GetCategoriesServiceTests
{
    private readonly Mock<IGetCategoriesRepository> _repository = new();
    private readonly Mock<IPermissionService> _permissions = new();

    private GetCategoriesService CreateService() => new(_repository.Object, _permissions.Object);

    [Fact(DisplayName = "When the user id is empty, GetCategories throws Unauthorized.")]
    public async Task GetCategories_EmptyUser_ThrowsUnauthorized()
    {
        // Arrange
        var service = CreateService();

        // Act
        var act = () => service.GetCategoriesAsync(Principal(Guid.Empty), new GetCategoriesQuery());

        // Assert
        var error = await Should.ThrowAsync<UnauthorizedAccessException>(act);
        error.Message.ShouldBe("User not authenticated");
        _repository.Verify(r => r.GetCategoriesAsync(It.IsAny<GetCategoriesQuery>()), Times.Never);
    }

    [Fact(DisplayName = "When the user lacks manage-categories, GetCategories throws Unauthorized.")]
    public async Task GetCategories_MissingPermission_ThrowsUnauthorized()
    {
        // Arrange
        var userId = Guid.NewGuid();
        _permissions.Setup(p => p.HasPermissionAsync(userId, PermissionConstants.ADMIN_MANAGE_CATEGORIES)).ReturnsAsync(false);
        var service = CreateService();

        // Act
        var act = () => service.GetCategoriesAsync(Principal(userId), new GetCategoriesQuery());

        // Assert
        var error = await Should.ThrowAsync<UnauthorizedAccessException>(act);
        error.Message.ShouldBe("User lacks permission to manage categories");
        _repository.Verify(r => r.GetCategoriesAsync(It.IsAny<GetCategoriesQuery>()), Times.Never);
    }

    [Fact(DisplayName = "When the caller is permitted, GetCategories forwards page, page size, and search.")]
    public async Task GetCategories_Permitted_ForwardsQuery()
    {
        // Arrange
        var userId = Guid.NewGuid();
        var query = new GetCategoriesQuery { Page = 2, PageSize = 5, SearchTerm = "tool" };
        var response = new GetCategoriesResponse { TotalCount = 1, Page = 2, PageSize = 5 };
        _permissions.Setup(p => p.HasPermissionAsync(userId, PermissionConstants.ADMIN_MANAGE_CATEGORIES)).ReturnsAsync(true);
        _repository.Setup(r => r.GetCategoriesAsync(query)).ReturnsAsync(response);
        var service = CreateService();

        // Act
        var result = await service.GetCategoriesAsync(Principal(userId), query);

        // Assert
        result.ShouldBe(response);
        _repository.Verify(r => r.GetCategoriesAsync(It.Is<GetCategoriesQuery>(item =>
            item.Page == 2 && item.PageSize == 5 && item.SearchTerm == "tool")), Times.Once);
    }

    private static ClaimsPrincipal Principal(Guid userId) =>
        new(new ClaimsIdentity([new Claim(ClaimTypes.NameIdentifier, userId.ToString())], "Test"));
}
