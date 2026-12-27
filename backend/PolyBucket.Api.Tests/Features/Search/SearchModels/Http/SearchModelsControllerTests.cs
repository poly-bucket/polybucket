using System;
using System.Reflection;
using System.Threading;
using System.Threading.Tasks;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.RateLimiting;
using Moq;
using PolyBucket.Api.Extensions;
using PolyBucket.Api.Features.Search.Domain;
using PolyBucket.Api.Features.Search.SearchModels.Domain;
using PolyBucket.Api.Features.Search.SearchModels.Http;
using Shouldly;
using Xunit;

namespace PolyBucket.Api.Tests.Features.Search.SearchModels.Http;

public class SearchModelsControllerTests
{
    private readonly Mock<ISearchModelsService> _service = new();

    private SearchModelsController CreateController() => new(_service.Object);

    [Fact(DisplayName = "When the query is empty, SearchModels returns BadRequest.")]
    public async Task SearchModels_EmptyQuery_ReturnsBadRequest()
    {
        // Arrange
        var controller = CreateController();

        // Act
        var result = await controller.SearchModels("   ", cancellationToken: CancellationToken.None);

        // Assert
        MessageOf(result.Result.ShouldBeOfType<BadRequestObjectResult>().Value).ShouldBe("Search query is required");
        _service.VerifyNoOtherCalls();
    }

    [Fact(DisplayName = "When the query exceeds 200 characters, SearchModels returns BadRequest.")]
    public async Task SearchModels_QueryTooLong_ReturnsBadRequest()
    {
        // Arrange
        var controller = CreateController();
        var query = new string('a', 201);

        // Act
        var result = await controller.SearchModels(query, cancellationToken: CancellationToken.None);

        // Assert
        MessageOf(result.Result.ShouldBeOfType<BadRequestObjectResult>().Value)
            .ShouldBe("Search query must be 200 characters or fewer");
        _service.VerifyNoOtherCalls();
    }

    [Fact(DisplayName = "When the query is 200 characters, SearchModels calls the service.")]
    public async Task SearchModels_QueryLength200_CallsService()
    {
        // Arrange
        var query = new string('b', 200);
        var response = new SearchResponse { Query = query, Type = SearchType.Models };
        _service
            .Setup(s => s.SearchModelsAsync(It.Is<SearchQuery>(q => q.Query == query && q.Type == SearchType.Models), It.IsAny<CancellationToken>()))
            .ReturnsAsync(response);
        var controller = CreateController();

        // Act
        var result = await controller.SearchModels(query, cancellationToken: CancellationToken.None);

        // Assert
        result.Result.ShouldBeOfType<OkObjectResult>().Value.ShouldBe(response);
    }

    [Theory(DisplayName = "Invalid page or page size returns BadRequest.")]
    [InlineData(0, 20, "Page must be greater than 0")]
    [InlineData(1, 0, "Page size must be between 1 and 100")]
    [InlineData(1, 101, "Page size must be between 1 and 100")]
    public async Task SearchModels_InvalidPaging_ReturnsBadRequest(int page, int pageSize, string message)
    {
        // Arrange
        var controller = CreateController();

        // Act
        var result = await controller.SearchModels("cats", page, pageSize, cancellationToken: CancellationToken.None);

        // Assert
        MessageOf(result.Result.ShouldBeOfType<BadRequestObjectResult>().Value).ShouldBe(message);
        _service.VerifyNoOtherCalls();
    }

    [Theory(DisplayName = "When the page size is 1 or 100, SearchModels calls the service.")]
    [InlineData(1)]
    [InlineData(100)]
    public async Task SearchModels_PageSizeBounds_CallsService(int pageSize)
    {
        // Arrange
        var response = new SearchResponse { Query = "cats", PageSize = pageSize, Type = SearchType.Models };
        _service
            .Setup(s => s.SearchModelsAsync(
                It.Is<SearchQuery>(q => q.Query == "cats" && q.PageSize == pageSize && q.Type == SearchType.Models),
                It.IsAny<CancellationToken>()))
            .ReturnsAsync(response);
        var controller = CreateController();

        // Act
        var result = await controller.SearchModels("cats", pageSize: pageSize, cancellationToken: CancellationToken.None);

        // Assert
        result.Result.ShouldBeOfType<OkObjectResult>().Value.ShouldBe(response);
    }

    [Fact(DisplayName = "When the query is valid, SearchModels returns Ok.")]
    public async Task SearchModels_Valid_ReturnsOk()
    {
        // Arrange
        var response = new SearchResponse { Query = "cat", TotalCount = 1 };
        _service.Setup(s => s.SearchModelsAsync(It.Is<SearchQuery>(q => q.Query == "cat"), It.IsAny<CancellationToken>()))
            .ReturnsAsync(response);
        var controller = CreateController();

        // Act
        var result = await controller.SearchModels("cat", cancellationToken: CancellationToken.None);

        // Assert
        result.Result.ShouldBeOfType<OkObjectResult>().Value.ShouldBe(response);
    }

    [Fact(DisplayName = "When the query is valid, SearchModels trims it, forces the models type, and passes category and sort.")]
    public async Task SearchModels_PassesFilters_TrimsQueryAndForcesModelsType()
    {
        // Arrange
        var response = new SearchResponse { Query = "cats", Type = SearchType.Models };
        _service
            .Setup(s => s.SearchModelsAsync(It.IsAny<SearchQuery>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync(response);
        var controller = CreateController();

        // Act
        var result = await controller.SearchModels(
            "  cats  ",
            page: 2,
            pageSize: 100,
            category: "Toys",
            sortBy: "downloads",
            sortDescending: true,
            cancellationToken: CancellationToken.None);

        // Assert
        result.Result.ShouldBeOfType<OkObjectResult>().Value.ShouldBe(response);
        _service.Verify(s => s.SearchModelsAsync(
            It.Is<SearchQuery>(q =>
                q.Query == "cats"
                && q.Page == 2
                && q.PageSize == 100
                && q.Type == SearchType.Models
                && q.Category == "Toys"
                && q.SortBy == "downloads"
                && q.SortDescending),
            It.IsAny<CancellationToken>()), Times.Once);
    }

    [Fact(DisplayName = "When the models search throws, SearchModels returns 500.")]
    public async Task SearchModels_RepositoryError_Returns500()
    {
        // Arrange
        _service
            .Setup(s => s.SearchModelsAsync(It.IsAny<SearchQuery>(), It.IsAny<CancellationToken>()))
            .ThrowsAsync(new InvalidOperationException("db"));
        var controller = CreateController();

        // Act
        var result = await controller.SearchModels("cats", cancellationToken: CancellationToken.None);

        // Assert
        var status = result.Result.ShouldBeOfType<ObjectResult>();
        status.StatusCode.ShouldBe(500);
        MessageOf(status.Value).ShouldBe("An error occurred while searching models");
    }

    [Fact(DisplayName = "When the models search is cancelled, the cancellation leaves the action.")]
    public async Task SearchModels_Cancellation_Propagates()
    {
        // Arrange
        _service
            .Setup(s => s.SearchModelsAsync(It.IsAny<SearchQuery>(), It.IsAny<CancellationToken>()))
            .ThrowsAsync(new OperationCanceledException());
        var controller = CreateController();

        // Act
        var act = () => controller.SearchModels("cats", cancellationToken: CancellationToken.None);

        // Assert
        await Should.ThrowAsync<OperationCanceledException>(act);
    }

    [Fact(DisplayName = "SearchModels uses the search-standard rate limiting policy.")]
    public void SearchModels_ShouldHaveSearchStandardRateLimiting()
    {
        // Arrange
        var method = typeof(SearchModelsController).GetMethod(nameof(SearchModelsController.SearchModels));

        // Act
        var attribute = method!.GetCustomAttribute<EnableRateLimitingAttribute>();

        // Assert
        attribute.ShouldNotBeNull();
        attribute!.PolicyName.ShouldBe(RequestSecurityServiceCollectionExtensions.SearchStandardPolicy);
    }

    private static string MessageOf(object? value)
    {
        var property = value?.GetType().GetProperty("message");
        property.ShouldNotBeNull();
        return property!.GetValue(value).ShouldBeOfType<string>();
    }
}
