using Moq;
using PolyBucket.Api.Features.Mcp.Tools;
using PolyBucket.Api.Features.Search.Domain;
using PolyBucket.Api.Features.Search.SearchModels.Domain;
using Shouldly;
using Xunit;

namespace PolyBucket.Api.Tests.Features.Mcp.Tools;

public class McpSearchToolsTests
{
    private readonly Mock<ISearchModelsService> _search = new();

    [Fact(DisplayName = "search_models returns an error when the query is empty.")]
    public async Task SearchModels_EmptyQuery_ReturnsErrorJson()
    {
        // Arrange
        var tools = new McpSearchTools(_search.Object);

        // Act
        var json = await tools.search_models("   ", cancellationToken: CancellationToken.None);

        // Assert
        json.ShouldContain("error");
        _search.VerifyNoOtherCalls();
    }

    [Fact(DisplayName = "search_models calls the search service for valid input.")]
    public async Task SearchModels_ValidQuery_CallsService()
    {
        // Arrange
        _search.Setup(s => s.SearchModelsAsync(It.IsAny<SearchQuery>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync(new SearchResponse { Query = "cube", Type = SearchType.Models });
        var tools = new McpSearchTools(_search.Object);

        // Act
        var json = await tools.search_models("cube", cancellationToken: CancellationToken.None);

        // Assert
        json.ShouldContain("cube");
    }
}