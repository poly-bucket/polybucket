using MediatR;
using PolyBucket.Api.Features.Collections.Domain;
using PolyBucket.Api.Features.ACL.Domain;
using PolyBucket.Api.Features.ACL.Services;
using PolyBucket.Api.Features.Collections.GetCollectionById.Http;
using PolyBucket.Api.Features.Collections.GetCollectionById.Repository;
using PolyBucket.Api.Features.Models.GetModelThumbnail.Domain;
using PolyBucket.Api.Features.Collections.Domain.Enums;
using System.Security.Claims;
using Microsoft.AspNetCore.Http;
using System;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;

namespace PolyBucket.Api.Features.Collections.GetCollectionById.Domain
{
    public class GetCollectionByIdQueryHandler(
        ICollectionRepository repository,
        IHttpContextAccessor httpContextAccessor,
        IThumbnailUrlResolver thumbnailUrlResolver,
        IPermissionService permissionService) : IRequestHandler<GetCollectionByIdQuery, GetCollectionByIdResult>
    {
        private readonly ICollectionRepository _repository = repository;
        private readonly IHttpContextAccessor _httpContextAccessor = httpContextAccessor;
        private readonly IThumbnailUrlResolver _thumbnailUrlResolver = thumbnailUrlResolver;
        private readonly IPermissionService _permissionService = permissionService;

        public async Task<GetCollectionByIdResult> Handle(GetCollectionByIdQuery request, CancellationToken cancellationToken)
        {
            var collection = await _repository.GetCollectionByIdAsync(request.Id);

            if (collection == null)
            {
                return GetCollectionByIdResult.NotFound();
            }

            var userId = _httpContextAccessor.HttpContext?.User.FindFirstValue(ClaimTypes.NameIdentifier);
            Guid? viewerUserId = Guid.TryParse(userId, out var parsedViewerId) ? parsedViewerId : null;
            var isOwner = viewerUserId.HasValue && collection.OwnerId == viewerUserId.Value;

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

            var canViewPrivateModels = viewerUserId.HasValue
                && await _permissionService.HasPermissionAsync(
                    viewerUserId.Value,
                    PermissionConstants.MODEL_VIEW_PRIVATE);

            var visibleModels = collection.CollectionModels
                .Where(cm => CollectionModelVisibility.IsVisibleToViewer(cm.Model, viewerUserId, canViewPrivateModels))
                .ToList();

            var dto = GetCollectionByIdMapper.ToDto(collection, visibleModels);
            await ResolveModelThumbnailsAsync(visibleModels, dto, cancellationToken);
            return GetCollectionByIdResult.Success(dto);
        }

        private async Task ResolveModelThumbnailsAsync(
            IReadOnlyList<CollectionModel> visibleModels,
            GetCollectionByIdResponseDto dto,
            CancellationToken cancellationToken)
        {
            foreach (var item in dto.CollectionModels)
            {
                if (item.Model == null)
                {
                    continue;
                }

                var source = visibleModels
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