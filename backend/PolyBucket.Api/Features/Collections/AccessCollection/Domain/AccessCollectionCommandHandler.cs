using MediatR;
using PolyBucket.Api.Features.Collections.Domain;
using PolyBucket.Api.Features.Collections.Domain.Enums;
using PolyBucket.Api.Features.Collections.AccessCollection.Repository;
using PolyBucket.Api.Features.Authentication.Services;
using PolyBucket.Api.Features.Models.GetModelThumbnail.Domain;
using System.Security.Claims;
using Microsoft.AspNetCore.Http;
using System;
using System.Threading;
using System.Threading.Tasks;

namespace PolyBucket.Api.Features.Collections.AccessCollection.Domain
{
    public class AccessCollectionCommandHandler(
        ICollectionRepository repository,
        IHttpContextAccessor httpContextAccessor,
        IPasswordHasher passwordHasher,
        IThumbnailUrlResolver thumbnailUrlResolver) : IRequestHandler<AccessCollectionCommand, AccessCollectionResponse>
    {
        private readonly ICollectionRepository _repository = repository;
        private readonly IHttpContextAccessor _httpContextAccessor = httpContextAccessor;
        private readonly IPasswordHasher _passwordHasher = passwordHasher;
        private readonly IThumbnailUrlResolver _thumbnailUrlResolver = thumbnailUrlResolver;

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
            var isOwner = userId != null && collection.OwnerId == Guid.Parse(userId);

            // Public collections are always accessible
            if (collection.Visibility == CollectionVisibility.Public)
            {
                return await AccessibleAsync(collection, cancellationToken);
            }

            // Private collections - only owner can access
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

                return await AccessibleAsync(collection, cancellationToken);
            }

            // Unlisted collections - owner can always access, others need password if set
            if (collection.Visibility == CollectionVisibility.Unlisted)
            {
                if (isOwner)
                {
                    return await AccessibleAsync(collection, cancellationToken);
                }

                // Check if password is required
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

                    // Verify password
                    if (!_passwordHasher.VerifyPassword(request.Password, collection.PasswordHash))
                    {
                        return new AccessCollectionResponse
                        {
                            Success = false,
                            Message = "Incorrect password",
                            RequiresPassword = true
                        };
                    }
                }

                return await AccessibleAsync(collection, cancellationToken);
            }

            return new AccessCollectionResponse
            {
                Success = false,
                Message = "Access denied"
            };
        }

        private async Task<AccessCollectionResponse> AccessibleAsync(Collection collection, CancellationToken cancellationToken)
        {
            var dto = AccessCollectionMapper.ToDto(collection);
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

            return new AccessCollectionResponse
            {
                Success = true,
                Collection = dto
            };
        }
    }
} 