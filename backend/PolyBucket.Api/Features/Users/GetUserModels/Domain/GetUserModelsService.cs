using System.Collections.Generic;
using System.Threading;
using System.Threading.Tasks;
using PolyBucket.Api.Features.Models.GetModelThumbnail.Domain;
using PolyBucket.Api.Features.Users.GetUserModels.Repository;

namespace PolyBucket.Api.Features.Users.GetUserModels.Domain;

public class GetUserModelsService(
    IGetUserModelsRepository repository,
    IThumbnailUrlResolver thumbnailUrlResolver) : IGetUserModelsService
{
    public async Task<GetUserModelsResult> GetUserPublicModelsAsync(GetUserModelsQuery query, CancellationToken cancellationToken = default)
    {
        var result = await repository.GetUserPublicModelsAsync(query, cancellationToken);
        var models = new List<UserModelListItemDto>();
        foreach (var model in result.Models)
        {
            model.ThumbnailUrl = await thumbnailUrlResolver.ResolveAsync(
                model.Id,
                model.Privacy,
                model.ThumbnailUrl,
                cancellationToken);
            models.Add(model);
        }

        result.Models = models;
        return result;
    }
}
