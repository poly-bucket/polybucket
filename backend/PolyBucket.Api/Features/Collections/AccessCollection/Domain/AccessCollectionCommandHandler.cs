using MediatR;
using Microsoft.Extensions.Logging;
using PolyBucket.Api.Common.Http;
using PolyBucket.Api.Features.ACL.Domain;
using PolyBucket.Api.Features.ACL.Services;
using PolyBucket.Api.Features.Collections.Domain;
using PolyBucket.Api.Features.Collections.Domain.Enums;
using PolyBucket.Api.Features.Collections.AccessCollection.Repository;
using PolyBucket.Api.Features.Authentication.Services;
using PolyBucket.Api.Features.Models.GetModelThumbnail.Domain;
using System.Security.Claims;
using Microsoft.AspNetCore.Http;
using System;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;

namespace PolyBucket.Api.Features.Collections.AccessCollection.Domain
{
    public class AccessCollectionCommandHandler(
        ICollectionRepository repository,
        IHttpContextAccessor httpContextAccessor,
        IPasswordHasher passwordHasher,
        IThumbnailUrlResolver thumbnailUrlResolver,
        IPermissionService permissionService,
        ILogger<AccessCollectionCommandHandler> logger) : IRequestHandler<AccessCollectionCommand, AccessCollectionResponse>
    {
        private readonly ICollectionRepository _repository = repository;
        private readonly IHttpContextAccessor _httpContextAccessor = httpContextAccessor;
        private readonly IPasswordHasher _passwordHasher = passwordHasher;
        private readonly IThumbnailUrlResolver _thumbnailUrlResolver = thumbnailUrlResolver;
        private readonly IPermissionService _permissionService = permissionService;
        private readonly ILogger<AccessCollectionCommandHandler> _logger = logger;

        public async Task<AccessCollectionResponse> Handle(AccessCollectionCommand request, CancellationToken cancellationToken)
        {
            var collection = await _repository.GetCollectionByIdAsync(request.CollectionId);

            if (collection == null)
            {
                return new AccessCollectionResponse
                {
                    Success = false,
                    Message = "Collection not found"
                };
            }

            var userId = _httpContextAccessor.HttpContext?.User.FindFirstValue(ClaimTypes.NameIdentifier);
            Guid? viewerUserId = Guid.TryParse(userId, out var parsedViewerId) ? parsedViewerId : null;
            var isOwner = viewerUserId.HasValue && collection.OwnerId == viewerUserId.Value;

            if (collection.Visibility == CollectionVisibility.Public)
            {
                return await AccessibleAsync(collection, viewerUserId, cancellationToken);
            }

            if (collection.Visibility == CollectionVisibility.Private)
            {
                if (!isOwner)
                {
                    return new AccessCollectionResponse
                    {
                        Success = false,
                        Message = "This collection is private"
                    };
                }

                return await AccessibleAsync(collection, viewerUserId, cancellationToken);
            }

            if (collection.Visibility == CollectionVisibility.Unlisted)
            {
                if (isOwner)
                {
                    return await AccessibleAsync(collection, viewerUserId, cancellationToken);
                }

                if (!string.IsNullOrEmpty(collection.PasswordHash))
                {
                    if (string.IsNullOrEmpty(request.Password))
                    {
                        return new AccessCollectionResponse
                        {
                            Success = false,
                            Message = "Password required to access this collection",
                            RequiresPassword = true
                        };
                    }

                    if (!_passwordHasher.VerifyPassword(request.Password, collection.PasswordHash))
                    {
                        var clientIp = _httpContextAccessor.HttpContext is { } ctx
                            ? ClientRequestInfoMapper.From(ctx).IpAddress
                            : "unknown";
                        _logger.LogWarning(
                            "Failed password attempt for collection {CollectionId} from {ClientIp} (UserId: {ViewerUserId})",
                            collection.Id,
                            clientIp,
                            viewerUserId);
                        return new AccessCollectionResponse
                        {
                            Success = false,
                            Message = "Incorrect password",
                            RequiresPassword = true
                        };
                    }
                }

                return await AccessibleAsync(collection, viewerUserId, cancellationToken);
            }

            return new AccessCollectionResponse
            {
                Success = false,
                Message = "Access denied"
            };
        }

        private async Task<AccessCollectionResponse> AccessibleAsync(
            Collection collection,
            Guid? viewerUserId,
            CancellationToken cancellationToken)
        {
            var canViewPrivateModels = viewerUserId.HasValue
                && await _permissionService.HasPermissionAsync(
                    viewerUserId.Value,
                    PermissionConstants.MODEL_VIEW_PRIVATE);

            var visibleModels = collection.CollectionModels
                .Where(cm => CollectionModelVisibility.IsVisibleToViewer(cm.Model, viewerUserId, canViewPrivateModels))
                .ToList();

            var dto = AccessCollectionMapper.ToDto(collection, visibleModels);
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

            return new AccessCollectionResponse
            {
                Success = true,
                Collection = dto
            };
        }
    }
}