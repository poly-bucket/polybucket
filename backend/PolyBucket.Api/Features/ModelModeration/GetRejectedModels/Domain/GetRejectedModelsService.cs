using PolyBucket.Api.Features.ModelModeration.GetRejectedModels.Repository;
using PolyBucket.Api.Features.Models.GetModelThumbnail.Domain;
using System.Threading;
using System.Threading.Tasks;

namespace PolyBucket.Api.Features.ModelModeration.GetRejectedModels.Domain;

public class GetRejectedModelsService(
    IGetRejectedModelsRepository repository,
    IThumbnailUrlResolver thumbnailUrlResolver) : IGetRejectedModelsService
{
    private readonly IGetRejectedModelsRepository _repository = repository;
    private readonly IThumbnailUrlResolver _thumbnailUrlResolver = thumbnailUrlResolver;

    public async Task<RejectedModelsResponse> GetAsync(int page, int pageSize, CancellationToken cancellationToken = default)
    {
        var response = await _repository.GetRejectedAsync(page, pageSize, cancellationToken);
        foreach (var item in response.Items)
        {
            item.ThumbnailUrl = await _thumbnailUrlResolver.ResolveAsync(
                item.Id,
                item.Privacy,
                item.ThumbnailUrl,
                cancellationToken);
        }

        return response;
    }
}