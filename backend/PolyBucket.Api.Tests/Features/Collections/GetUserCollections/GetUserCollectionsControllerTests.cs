using System;
using System.Threading;
using System.Threading.Tasks;
using Microsoft.AspNetCore.Mvc;
using Moq;
using PolyBucket.Api.Features.ACL.Services;
using PolyBucket.Api.Features.Collections.GetUserCollections.Domain;
using PolyBucket.Api.Features.Collections.GetUserCollections.Http;
using PolyBucket.Api.Tests.Testing;
using Shouldly;
using Xunit;

namespace PolyBucket.Api.Tests.Features.Collections.GetUserCollections;

public class GetUserCollectionsControllerTests
{
    private readonly Mock<IGetUserCollectionsService> _service = new();
    private readonly Mock<IPermissionService> _permissions = new();
    private readonly Guid _userId = Guid.NewGuid();

    private GetUserCollectionsController CreateController(Guid? userId)
    {
        _permissions.Setup(p => p.HasPermissionAsync(It.IsAny<Guid>(), It.IsAny<string>())).ReturnsAsync(false);
        return new GetUserCollectionsController(_service.Object, _permissions.Object).WithUser(userId);
    }

    [Fact(DisplayName = "When the current user requests collections, GetCurrentUserCollections returns Ok with paging.")]
    public async Task GetCurrentUserCollections_Valid_ReturnsOk()
    {
        // Arrange
        var response = new GetUserCollectionsResponseDto { Page = 1, PageSize = 12 };
        _service.Setup(s => s.GetUserCollectionsAsync(It.IsAny<GetUserCollectionsQuery>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync(response);

        // Act
        var result = await CreateController(_userId).GetCurrentUserCollections();

        // Assert
        result.Result.ShouldBeOfType<OkObjectResult>().Value.ShouldBe(response);
    }

    [Fact(DisplayName = "When the current user has no id claim, GetCurrentUserCollections returns Unauthorized.")]
    public async Task GetCurrentUserCollections_NoUser_ReturnsUnauthorized()
    {
        // Act
        var result = await CreateController(null).GetCurrentUserCollections();

        // Assert
        result.Result.ShouldBeOfType<UnauthorizedObjectResult>();
        _service.VerifyNoOtherCalls();
    }

    [Fact(DisplayName = "When collections are requested by user id, GetCollectionsByUserId returns Ok.")]
    public async Task GetCollectionsByUserId_ReturnsOk()
    {
        // Arrange
        var response = new GetUserCollectionsResponseDto { TotalCount = 2 };
        _service.Setup(s => s.GetUserCollectionsAsync(It.IsAny<GetUserCollectionsQuery>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync(response);

        // Act
        var result = await CreateController(null).GetCollectionsByUserId(_userId);

        // Assert
        result.Result.ShouldBeOfType<OkObjectResult>().Value.ShouldBe(response);
    }

    [Fact(DisplayName = "When the target user profile is private, GetCollectionsByUserId returns Forbidden.")]
    public async Task GetCollectionsByUserId_PrivateProfile_ReturnsForbidden()
    {
        // Arrange
        _service.Setup(s => s.GetUserCollectionsAsync(It.IsAny<GetUserCollectionsQuery>(), It.IsAny<CancellationToken>()))
            .ThrowsAsync(new UnauthorizedAccessException());

        // Act
        var result = await CreateController(null).GetCollectionsByUserId(_userId);

        // Assert
        result.Result.ShouldBeOfType<ObjectResult>().StatusCode.ShouldBe(403);
    }

    [Fact(DisplayName = "When page is 0 and pageSize is 0 or 101, GetCurrentUserCollections clamps them to 1 and 12.")]
    public async Task GetCurrentUserCollections_InvalidPaging_Clamps()
    {
        // Arrange
        var captured = new List<GetUserCollectionsQuery>();
        _service
            .Setup(s => s.GetUserCollectionsAsync(It.IsAny<GetUserCollectionsQuery>(), It.IsAny<CancellationToken>()))
            .Callback<GetUserCollectionsQuery, CancellationToken>((query, _) => captured.Add(query))
            .ReturnsAsync(new GetUserCollectionsResponseDto());
        var controller = CreateController(_userId);

        // Act
        await controller.GetCurrentUserCollections(page: 0, pageSize: 0);
        await controller.GetCurrentUserCollections(page: 2, pageSize: 101);

        // Assert
        captured[0].Page.ShouldBe(1);
        captured[0].PageSize.ShouldBe(12);
        captured[1].Page.ShouldBe(2);
        captured[1].PageSize.ShouldBe(12);
    }
}
