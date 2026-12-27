using Microsoft.Extensions.Logging;
using PolyBucket.Api.Features.ACL.Domain;
using PolyBucket.Api.Features.ACL.Services;
using PolyBucket.Api.Features.Authentication.Services;
using PolyBucket.Api.Features.Categories.DeleteAllCategories.Repository;
using System;
using System.Security.Claims;
using System.Threading;
using System.Threading.Tasks;

namespace PolyBucket.Api.Features.Categories.DeleteAllCategories.Domain
{
    public class DeleteAllCategoriesService(
        IDeleteAllCategoriesRepository deleteAllCategoriesRepository,
        IPermissionService permissionService,
        IPasswordHasher passwordHasher,
        ILogger<DeleteAllCategoriesService> logger) : IDeleteAllCategoriesService
    {
        private readonly IDeleteAllCategoriesRepository _deleteAllCategoriesRepository = deleteAllCategoriesRepository;
        private readonly IPermissionService _permissionService = permissionService;
        private readonly IPasswordHasher _passwordHasher = passwordHasher;
        private readonly ILogger<DeleteAllCategoriesService> _logger = logger;

        public async Task<DeleteAllCategoriesResponse> DeleteAllCategoriesAsync(
            DeleteAllCategoriesRequest request,
            ClaimsPrincipal user,
            CancellationToken cancellationToken)
        {
            var userIdClaim = user.FindFirst(ClaimTypes.NameIdentifier)?.Value;
            if (string.IsNullOrEmpty(userIdClaim) || !Guid.TryParse(userIdClaim, out var userId) || userId == Guid.Empty)
            {
                throw new UnauthorizedAccessException("User not authenticated");
            }

            if (string.IsNullOrWhiteSpace(request.AdminPassword))
            {
                throw new UnauthorizedAccessException("Admin password is required");
            }

            if (!await _permissionService.HasPermissionAsync(userId, PermissionConstants.ADMIN_MANAGE_CATEGORIES))
            {
                throw new UnauthorizedAccessException("User lacks permission to manage categories");
            }

            var passwordHash = await _deleteAllCategoriesRepository.GetUserPasswordHashAsync(userId, cancellationToken);
            if (string.IsNullOrWhiteSpace(passwordHash) || !_passwordHasher.VerifyPassword(request.AdminPassword, passwordHash))
            {
                _logger.LogWarning("Admin {AdminId} failed password verification while attempting to delete ALL categories", userId);
                throw new UnauthorizedAccessException("Invalid admin password");
            }

            _logger.LogWarning("Admin {AdminId} is attempting to delete ALL categories", userId);

            var deletedCount = await _deleteAllCategoriesRepository.DeleteAllCategoriesAndReturnCountAsync(
                userId,
                cancellationToken);

            if (deletedCount == 0)
            {
                return new DeleteAllCategoriesResponse
                {
                    Success = true,
                    Message = "No categories found to delete",
                    DeletedCount = 0,
                    DeletedAt = DateTime.UtcNow
                };
            }

            _logger.LogCritical(
                "Admin {AdminId} has deleted ALL {CategoryCount} categories from the system",
                userId,
                deletedCount);

            return new DeleteAllCategoriesResponse
            {
                Success = true,
                Message = $"Successfully deleted {deletedCount} categories",
                DeletedCount = deletedCount,
                DeletedAt = DateTime.UtcNow
            };
        }
    }
}
