using MediatR;
using PolyBucket.Api.Features.Collections.GetCollectionById.Http;
using PolyBucket.Api.Features.Collections.GetCollectionById.Repository;
using PolyBucket.Api.Features.Models.GetModelThumbnail.Domain;
using PolyBucket.Api.Features.Collections.Domain.Enums;
using System.Security.Claims;
using Microsoft.AspNetCore.Http;
using System;
using System.Threading;
using System.Threading.Tasks;

namespace PolyBucket.Api.Features.Collections.GetCollectionById.Domain
{
    public class GetCollectionByIdQueryHandler(
        ICollectionRepository repository,
        IHttpContextAccessor httpContextAccessor,
        IThumbnailUrlResolver thumbnailUrlResolver) : IRequestHandler<GetCollectionByIdQuery, GetCollectionByIdResult>
    {
        private readonly ICollectionRepository _repository = repository;
        private readonly IHttpContextAccessor _httpContextAccessor = httpContextAccessor;
        private readonly IThumbnailUrlResolver _thumbnailUrlResolver = thumbnailUrlResolver;

        public async Task<GetCollectionByIdResult> Handle(GetCollectionByIdQuery request, CancellationToken cancellationToken)
        {
            var collection = await _repository.GetCollectionByIdAsync(request.Id);

            if (collection == null)
            {
                return GetCollectionByIdResult.NotFound();
            }

            var userId = _httpContextAccessor.HttpContext?.User.FindFirstValue(ClaimTypes.NameIdentifier);
            var isOwner = userId != null && collection.OwnerId == Guid.Parse(userId);

            if (!isOwner && collection.Visibility == CollectionVisibility.Private)
            {
                return GetCollectionByIdResult.NotFound();
            }

            if (!isOwner
                && collection.Visibility == CollectionVisibility.Unlisted
                && !string.IsNullOrEmpty(collection.PasswordHash))
            {
                return GetCollectionByIdResult.PasswordRequired();
            }

            var dto = GetCollectionByIdMapper.ToDto(collection);
            await ResolveModelThumbnailsAsync(collection, dto, cancellationToken);
            return GetCollectionByIdResult.Success(dto);
        }

        private async Task ResolveModelThumbnailsAsync(
            Collection collection,
            GetCollectionByIdResponseDto dto,
            CancellationToken cancellationToken)
        {
            foreach (var item in dto.CollectionModels)
            {
                if (item.Model == null)
                {
                    continue;
                }

                var source = collection.CollectionModels
                    .FirstOrDefault(entry => entry.ModelId == item.ModelId)
                    ?.Model;
                if (source == null)
                {
                    continue;
                }

                item.Model.ThumbnailUrl = await _thumbnailUrlResolver.ResolveAsync(
                    source.Id,
                    source.Privacy,
                    source.ThumbnailUrl,
                    cancellationToken);
            }
        }
    }
} 