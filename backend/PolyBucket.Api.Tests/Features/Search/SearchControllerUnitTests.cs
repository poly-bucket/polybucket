using System;
using System.Reflection;
using System.Threading;
using System.Threading.Tasks;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.RateLimiting;
using Moq;
using PolyBucket.Api.Extensions;
using PolyBucket.Api.Features.Search.Domain;
using PolyBucket.Api.Features.Search.Search.Domain;
using PolyBucket.Api.Features.Search.Search.Http;
using Shouldly;
using Xunit;

namespace PolyBucket.Api.Tests.Features.Search;

public class SearchControllerUnitTests
{
    private readonly Mock<ISearchService> _service = new();

    private SearchController CreateController() => new(_service.Object);

    [Fact(DisplayName = "When the query is empty, search returns BadRequest.")]
    public async Task Search_EmptyQuery_ReturnsBadRequest()
    {
        // Arrange
        var controller = CreateController();

        // Act
        var result = await controller.Search("   ", cancellationToken: CancellationToken.None);

        // Assert
        MessageOf(result.Result.ShouldBeOfType<BadRequestObjectResult>().Value).ShouldBe("Search query is required");
        _service.VerifyNoOtherCalls();
    }

    [Fact(DisplayName = "When the query exceeds 200 characters, search returns BadRequest.")]
    public async Task Search_QueryTooLong_ReturnsBadRequest()
    {
        // Arrange
        var controller = CreateController();
        var query = new string('a', 201);

        // Act
        var result = await controller.Search(query, cancellationToken: CancellationToken.None);

        // Assert
        MessageOf(result.Result.ShouldBeOfType<BadRequestObjectResult>().Value)
            .ShouldBe("Search query must be 200 characters or fewer");
        _service.VerifyNoOtherCalls();
    }

    [Fact(DisplayName = "When the query is 200 characters, search calls the service.")]
    public async Task Search_QueryLength200_CallsService()
    {
        // Arrange
        var query = new string('b', 200);
        var response = new SearchResponse { Query = query };
        _service
            .Setup(s => s.SearchAsync(It.Is<SearchQuery>(q => q.Query == query), It.IsAny<CancellationToken>()))
            .ReturnsAsync(response);
        var controller = CreateController();

        // Act
        var result = await controller.Search(query, cancellationToken: CancellationToken.None);

        // Assert
        result.Result.ShouldBeOfType<OkObjectResult>().Value.ShouldBe(response);
    }

    [Theory(DisplayName = "Invalid page or page size returns BadRequest.")]
    [InlineData(0, 20, "Page must be greater than 0")]
    [InlineData(1, 0, "Page size must be between 1 and 100")]
    [InlineData(1, 101, "Page size must be between 1 and 100")]
    public async Task Search_InvalidPaging_ReturnsBadRequest(int page, int pageSize, string message)
    {
        // Arrange
        var controller = CreateController();

        // Act
        var result = await controller.Search("cats", page, pageSize, cancellationToken: CancellationToken.None);

        // Assert
        MessageOf(result.Result.ShouldBeOfType<BadRequestObjectResult>().Value).ShouldBe(message);
        _service.VerifyNoOtherCalls();
    }

    [Theory(DisplayName = "When the page size is 1 or 100, search calls the service.")]
    [InlineData(1)]
    [InlineData(100)]
    public async Task Search_PageSizeBounds_CallsService(int pageSize)
    {
        // Arrange
        var response = new SearchResponse { Query = "cats", PageSize = pageSize };
        _service
            .Setup(s => s.SearchAsync(It.Is<SearchQuery>(q => q.Query == "cats" && q.PageSize == pageSize), It.IsAny<CancellationToken>()))
            .ReturnsAsync(response);
        var controller = CreateController();

        // Act
        var result = await controller.Search("cats", pageSize: pageSize, cancellationToken: CancellationToken.None);

        // Assert
        result.Result.ShouldBeOfType<OkObjectResult>().Value.ShouldBe(response);
    }

    [Fact(DisplayName = "When the query is valid, search trims it and passes category, type, and sort.")]
    public async Task Search_PassesFilters_TrimsQuery()
    {
        // Arrange
        var response = new SearchResponse { Query = "cats" };
        _service
            .Setup(s => s.SearchAsync(It.IsAny<SearchQuery>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync(response);
        var controller = CreateController();

        // Act
        var result = await controller.Search(
            "  cats  ",
            page: 2,
            pageSize: 100,
            type: SearchType.Users,
            category: "Toys",
            sortBy: "downloads",
            sortDescending: true,
            cancellationToken: CancellationToken.None);

        // Assert
        result.Result.ShouldBeOfType<OkObjectResult>().Value.ShouldBe(response);
        _service.Verify(s => s.SearchAsync(
            It.Is<SearchQuery>(q =>
                q.Query == "cats"
                && q.Page == 2
                && q.PageSize == 100
                && q.Type == SearchType.Users
                && q.Category == "Toys"
                && q.SortBy == "downloads"
                && q.SortDescending),
            It.IsAny<CancellationToken>()), Times.Once);
    }

    [Fact(DisplayName = "When the repository throws, search returns 500.")]
    public async Task Search_RepositoryError_Returns500()
    {
        // Arrange
        _service
            .Setup(r => r.SearchAsync(It.IsAny<SearchQuery>(), It.IsAny<CancellationToken>()))
            .ThrowsAsync(new InvalidOperationException("db"));
        var controller = CreateController();

        // Act
        var result = await controller.Search("cats", cancellationToken: CancellationToken.None);

        // Assert
        var status = result.Result.ShouldBeOfType<ObjectResult>();
        status.StatusCode.ShouldBe(500);
        MessageOf(status.Value).ShouldBe("An error occurred while searching");
    }

    [Fact(DisplayName = "When the search is cancelled, the cancellation leaves the action.")]
    public async Task Search_Cancellation_Propagates()
    {
        // Arrange
        _service
            .Setup(r => r.SearchAsync(It.IsAny<SearchQuery>(), It.IsAny<CancellationToken>()))
            .ThrowsAsync(new OperationCanceledException());
        var controller = CreateController();

        // Act
        var act = () => controller.Search("cats", cancellationToken: CancellationToken.None);

        // Assert
        await Should.ThrowAsync<OperationCanceledException>(act);
    }

    [Fact(DisplayName = "When the query is valid, search returns Ok with repository results.")]
    public async Task Search_Valid_ReturnsOk()
    {
        // Arrange
        var response = new SearchResponse { Query = "cats", TotalCount = 1, Page = 1, PageSize = 20 };
        _service
            .Setup(r => r.SearchAsync(It.Is<SearchQuery>(q => q.Query == "cats"), It.IsAny<CancellationToken>()))
            .ReturnsAsync(response);
        var controller = CreateController();

        // Act
        var result = await controller.Search("  cats  ", cancellationToken: CancellationToken.None);

        // Assert
        result.Result.ShouldBeOfType<OkObjectResult>().Value.ShouldBe(response);
    }

    [Fact(DisplayName = "Search uses the search-standard rate limiting policy.")]
    public void Search_ShouldHaveSearchStandardRateLimiting()
    {
        // Arrange
        var method = typeof(SearchController).GetMethod(nameof(SearchController.Search));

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
