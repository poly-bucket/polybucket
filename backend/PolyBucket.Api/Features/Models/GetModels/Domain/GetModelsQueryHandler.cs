using MediatR;
using Microsoft.Extensions.Logging;
using PolyBucket.Api.Features.Models.GetModels.Repository;
using System;
using System.Threading;
using System.Threading.Tasks;
using PolyBucket.Api.Features.Models.GetModels.Domain;
using PolyBucket.Api.Features.Models.Common;
using PolyBucket.Api.Features.Models.GetModelThumbnail.Domain;
using PolyBucket.Api.Features.Federation.Domain;
using System.Linq;

namespace PolyBucket.Api.Features.Models.GetModels.Domain
{
    public class GetModelsQueryHandler(
        IGetModelsRepository repository,
        ILogger<GetModelsQueryHandler> logger,
        IStorageService storageService,
        IThumbnailUrlResolver thumbnailUrlResolver,
        IFederatedProvenanceLookup provenanceLookup) : IRequestHandler<GetModelsQuery, GetModelsResponse>
    {
        private readonly IGetModelsRepository _repository = repository;
        private readonly ILogger<GetModelsQueryHandler> _logger = logger;
        private readonly IStorageService _storageService = storageService;
        private readonly IThumbnailUrlResolver _thumbnailUrlResolver = thumbnailUrlResolver;
        private readonly IFederatedProvenanceLookup _provenanceLookup = provenanceLookup;

        public async Task<GetModelsResponse> Handle(GetModelsQuery request, CancellationToken cancellationToken)
        {
            try
            {
                var (models, totalCount) = await _repository.GetModelsAsync(request.Page, request.Take, request.SortBy);
                var totalPages = (int)Math.Ceiling(totalCount / (double)request.Take);

                // Generate fresh presigned URLs for all models
                foreach (var model in models)
                {
                    // Generate fresh presigned URL for FileUrl (stored as object key)
                    if (!string.IsNullOrEmpty(model.FileUrl))
                    {
                        model.FileUrl = await _storageService.GetPresignedUrlAsync(model.FileUrl, TimeSpan.FromHours(1), cancellationToken);
                    }

                    if (!string.IsNullOrEmpty(model.ThumbnailUrl))
                    {
                        model.ThumbnailUrl = await _thumbnailUrlResolver.ResolveAsync(
                            model.Id,
                            model.Privacy,
                            model.ThumbnailUrl,
                            cancellationToken);
                    }
                }

                var dtos = models.Select(ModelDtoMapper.ToDto).ToList();
                var provenanceById = await _provenanceLookup.GetByInstanceIdsAsync(
                    FederatedProvenanceEnricher.CollectInstanceIdsFromModelDtos(dtos),
                    cancellationToken);
                foreach (var dto in dtos)
                {
                    FederatedProvenanceEnricher.ApplyToModelDto(dto, provenanceById);
                }

                return new GetModelsResponse
                {
                    Models = dtos,
                    TotalCount = totalCount,
                    Page = request.Page,
                    TotalPages = totalPages
                };
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error getting models for page {Page}", request.Page);
                throw;
            }
        }
    }
} 