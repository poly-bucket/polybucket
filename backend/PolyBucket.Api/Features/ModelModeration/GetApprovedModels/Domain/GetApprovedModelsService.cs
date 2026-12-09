using PolyBucket.Api.Features.ModelModeration.GetApprovedModels.Repository;
using PolyBucket.Api.Features.Models.GetModelThumbnail.Domain;
using System.Threading;
using System.Threading.Tasks;

namespace PolyBucket.Api.Features.ModelModeration.GetApprovedModels.Domain;

public class GetApprovedModelsService(
    IGetApprovedModelsRepository repository,
    IThumbnailUrlResolver thumbnailUrlResolver) : IGetApprovedModelsService
{
    private readonly IGetApprovedModelsRepository _repository = repository;
    private readonly IThumbnailUrlResolver _thumbnailUrlResolver = thumbnailUrlResolver;

    public async Task<ApprovedModelsResponse> GetAsync(int page, int pageSize, CancellationToken cancellationToken = default)
    {
        var response = await _repository.GetApprovedAsync(page, pageSize, cancellationToken);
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