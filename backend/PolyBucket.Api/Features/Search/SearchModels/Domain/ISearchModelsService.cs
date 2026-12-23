using System.Collections.Generic;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;
using PolyBucket.Api.Features.Federation.Domain;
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
    IThumbnailUrlResolver thumbnailUrlResolver,
    IFederatedProvenanceLookup provenanceLookup) : ISearchModelsService
{
    public async Task<SearchResponse> SearchModelsAsync(SearchQuery query, CancellationToken cancellationToken = default)
    {
        var response = await repository.SearchModelsAsync(query, cancellationToken);
        var materialized = response.Results.ToList();
        foreach (var item in materialized)
        {
            if (item.Type == SearchResultType.Model)
            {
                item.ThumbnailUrl = await thumbnailUrlResolver.ResolveAsync(
                    item.Id,
                    PrivacySettings.Public,
                    item.ThumbnailUrl,
                    cancellationToken);
            }
        }

        var provenanceById = await provenanceLookup.GetByInstanceIdsAsync(
            FederatedProvenanceEnricher.CollectInstanceIdsFromSearchResults(materialized),
            cancellationToken);
        foreach (var item in materialized)
        {
            FederatedProvenanceEnricher.ApplyToSearchResult(item, provenanceById);
        }

        response.Results = materialized;
        return response;
    }
}
