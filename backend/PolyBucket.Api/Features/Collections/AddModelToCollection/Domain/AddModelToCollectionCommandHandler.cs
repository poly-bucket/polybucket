using MediatR;
using PolyBucket.Api.Features.ACL.Domain;
using PolyBucket.Api.Features.ACL.Services;
using PolyBucket.Api.Features.Collections.AddModelToCollection.Repository;
using System.Security.Claims;
using Microsoft.AspNetCore.Http;
using System;
using System.Threading;
using System.Threading.Tasks;

namespace PolyBucket.Api.Features.Collections.AddModelToCollection.Domain
{
    public class AddModelToCollectionCommandHandler(
        ICollectionRepository repository,
        IHttpContextAccessor httpContextAccessor,
        IPermissionService permissionService) : IRequestHandler<AddModelToCollectionCommand>
    {
        private readonly ICollectionRepository _repository = repository;
        private readonly IHttpContextAccessor _httpContextAccessor = httpContextAccessor;
        private readonly IPermissionService _permissionService = permissionService;

        public async Task Handle(AddModelToCollectionCommand request, CancellationToken cancellationToken)
        {
            var userId = _httpContextAccessor.HttpContext?.User.FindFirstValue(ClaimTypes.NameIdentifier);
            if (string.IsNullOrEmpty(userId) || !Guid.TryParse(userId, out var callerUserId))
            {
                throw new UnauthorizedAccessException("User is not authenticated.");
            }

            var collection = await _repository.GetCollectionByIdAsync(request.CollectionId);
            if (collection == null)
            {
                throw new KeyNotFoundException("Collection not found.");
            }

            if (collection.OwnerId != callerUserId)
            {
                throw new UnauthorizedAccessException("User is not authorized to modify this collection.");
            }

            var model = await _repository.GetModelPrivacyInfoAsync(request.ModelId);
            if (model == null || model.DeletedAt != null)
            {
                throw new KeyNotFoundException("Model not found.");
            }

            if (model.Privacy == PrivacySettings.Private)
            {
                var canViewPrivate = model.AuthorId == callerUserId
                    || await _permissionService.HasPermissionAsync(
                        callerUserId,
                        PermissionConstants.MODEL_VIEW_PRIVATE);
                if (!canViewPrivate)
                {
                    throw new KeyNotFoundException("Model not found.");
                }
            }

            var isModelInCollection = await _repository.IsModelInCollectionAsync(request.CollectionId, request.ModelId);
            if (isModelInCollection)
            {
                throw new InvalidOperationException("Model is already in this collection.");
            }

            await _repository.AddModelToCollectionAsync(request.CollectionId, request.ModelId);
        }
    }
}