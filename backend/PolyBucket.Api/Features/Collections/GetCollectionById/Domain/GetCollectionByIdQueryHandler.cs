using MediatR;
using PolyBucket.Api.Features.Collections.GetCollectionById.Http;
using PolyBucket.Api.Features.Collections.GetCollectionById.Repository;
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
        IStorageService storageService) : IRequestHandler<GetCollectionByIdQuery, GetCollectionByIdResult>
    {
        private readonly ICollectionRepository _repository = repository;
        private readonly IHttpContextAccessor _httpContextAccessor = httpContextAccessor;
        private readonly IStorageService _storageService = storageService;
        private static readonly TimeSpan ThumbnailUrlLifetime = TimeSpan.FromHours(1);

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
            await PresignModelThumbnailsAsync(dto, cancellationToken);
            return GetCollectionByIdResult.Success(dto);
        }

        private async Task PresignModelThumbnailsAsync(GetCollectionByIdResponseDto dto, CancellationToken cancellationToken)
        {
            foreach (var item in dto.CollectionModels)
            {
                var thumbnailUrl = item.Model?.ThumbnailUrl;
                if (string.IsNullOrWhiteSpace(thumbnailUrl) || IsAbsoluteHttpUrl(thumbnailUrl))
                {
                    continue;
                }

                item.Model!.ThumbnailUrl = await _storageService.GetPresignedUrlAsync(
                    thumbnailUrl,
                    ThumbnailUrlLifetime,
                    cancellationToken);
            }
        }

        private static bool IsAbsoluteHttpUrl(string value) =>
            value.StartsWith("http://", StringComparison.OrdinalIgnoreCase)
            || value.StartsWith("https://", StringComparison.OrdinalIgnoreCase);
    }
} 