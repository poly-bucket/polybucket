using System.ComponentModel;
using Microsoft.AspNetCore.Authorization;
using ModelContextProtocol.Server;
using PolyBucket.Api.Features.Mcp.Authorization;
using PolyBucket.Api.Features.Search.Domain;
using PolyBucket.Api.Features.Search.SearchModels.Domain;

namespace PolyBucket.Api.Features.Mcp.Tools;

[McpServerToolType]
public sealed class McpSearchTools(ISearchModelsService searchModelsService)
{
    [McpServerTool]
    [Description("Searches public 3D models by text query.")]
    [Authorize(Policy = McpAuthorizationPolicies.SearchModels)]
    public async Task<string> search_models(
        string query,
        int page = 1,
        int pageSize = 20,
        string? category = null,
        CancellationToken cancellationToken = default)
    {
        if (string.IsNullOrWhiteSpace(query))
        {
            return McpJson.Serialize(new { error = "Search query is required." });
        }

        if (query.Length > 200)
        {
            return McpJson.Serialize(new { error = "Search query must be 200 characters or fewer." });
        }

        if (page < 1 || pageSize is < 1 or > 100)
        {
            return McpJson.Serialize(new { error = "Invalid paging parameters." });
        }

        var searchQuery = new SearchQuery
        {
            Query = query.Trim(),
            Page = page,
            PageSize = pageSize,
            Type = SearchType.Models,
            Category = category
        };

        var response = await searchModelsService.SearchModelsAsync(searchQuery, cancellationToken);
        return McpJson.Serialize(response);
    }
}