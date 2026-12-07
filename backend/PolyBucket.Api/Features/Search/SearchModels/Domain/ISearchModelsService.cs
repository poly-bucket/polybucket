using System.Collections.Generic;
using System.Threading;
using System.Threading.Tasks;
using PolyBucket.Api.Features.Models.GetModelThumbnail.Domain;
using PolyBucket.Api.Features.Search.Domain;
using PolyBucket.Api.Features.Search.SearchModels.Repository;
using PolyBucket.Database.Entities.Models.Enums;

namespace PolyBucket.Api.Features.Search.SearchModels.Domain;

public interface ISearchModelsService
{
    Task<SearchResponse> SearchModelsAsync(SearchQuery query, CancellationToken cancellationToken = default);
}

public class SearchModelsService(
    ISearchModelsRepository repository,
    IThumbnailUrlResolver thumbnailUrlResolver) : ISearchModelsService
{
    public async Task<SearchResponse> SearchModelsAsync(SearchQuery query, CancellationToken cancellationToken = default)
    {
        var response = await repository.SearchModelsAsync(query, cancellationToken);
        var results = new List<SearchResultItem>();
        foreach (var item in response.Results)
        {
            if (item.Type == SearchResultType.Model)
            {
                item.ThumbnailUrl = await thumbnailUrlResolver.ResolveAsync(
                    item.Id,
                    PrivacySettings.Public,
                    item.ThumbnailUrl,
                    cancellationToken);
            }

            results.Add(item);
        }

        response.Results = results;
        return response;
    }
}
