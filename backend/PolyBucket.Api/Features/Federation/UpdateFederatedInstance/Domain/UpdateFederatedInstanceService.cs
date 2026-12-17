using System.Security.Claims;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;
using PolyBucket.Api.Features.Federation.Services;
using PolyBucket.Api.Features.Federation.UpdateFederatedInstance.Http;
using PolyBucket.Api.Features.Federation.UpdateFederatedInstance.Repository;

namespace PolyBucket.Api.Features.Federation.UpdateFederatedInstance.Domain;

public interface IUpdateFederatedInstanceService
{
    Task<ActionResult<UpdateFederatedInstanceResponse>> UpdateFederatedInstanceAsync(
        Guid id,
        UpdateFederatedInstanceRequest request,
        CancellationToken cancellationToken = default);
}

public class UpdateFederatedInstanceService(
    IUpdateFederatedInstanceRepository repository,
    IHttpContextAccessor httpContextAccessor,
    FederationRemoteUrlPolicy urlPolicy) : IUpdateFederatedInstanceService
{
    public async Task<ActionResult<UpdateFederatedInstanceResponse>> UpdateFederatedInstanceAsync(
        Guid id,
        UpdateFederatedInstanceRequest request,
        CancellationToken cancellationToken = default)
    {
        var existing = await repository.GetFederatedInstanceAsync(id, cancellationToken);
        if (existing == null)
        {
            return new NotFoundObjectResult($"Federated instance with ID {id} not found");
        }

        if (!string.IsNullOrWhiteSpace(request.Name))
        {
            existing.Name = request.Name;
        }

        if (!string.IsNullOrWhiteSpace(request.BaseUrl))
        {
            if (!Uri.TryCreate(request.BaseUrl, UriKind.Absolute, out var baseUri))
            {
                return new BadRequestObjectResult("Invalid base URL format");
            }

            if (!urlPolicy.IsAllowed(baseUri))
            {
                return new BadRequestObjectResult("Instance base URL is not allowed");
            }

            existing.BaseUrl = request.BaseUrl.TrimEnd('/');
        }

        if (request.Description != null)
        {
            existing.Description = request.Description;
        }

        if (request.PublicKey != null)
        {
            existing.PublicKey = request.PublicKey;
        }

        if (request.SharedSecret != null)
        {
            existing.SharedSecret = request.SharedSecret;
        }

        if (request.IsEnabled.HasValue)
        {
            existing.IsEnabled = request.IsEnabled.Value;
        }

        if (request.Status != null && Enum.TryParse<FederationStatus>(request.Status, true, out var status))
        {
            existing.Status = status;
        }

        var syncScheduleChanged = false;
        if (request.SyncMode != null)
        {
            if (!Enum.TryParse<SyncMode>(request.SyncMode, true, out var parsedSyncMode))
            {
                return new BadRequestObjectResult("Invalid sync mode");
            }

            existing.SyncMode = parsedSyncMode;
            syncScheduleChanged = true;
        }

        if (request.SyncInterval != null)
        {
            if (string.IsNullOrWhiteSpace(request.SyncInterval))
            {
                existing.SyncInterval = null;
                syncScheduleChanged = true;
            }
            else if (Enum.TryParse<SyncInterval>(request.SyncInterval, true, out var parsedInterval))
            {
                existing.SyncInterval = parsedInterval;
                syncScheduleChanged = true;
            }
            else
            {
                return new BadRequestObjectResult("Invalid sync interval");
            }
        }

        if (request.AutoImportNewModels.HasValue)
        {
            existing.AutoImportNewModels = request.AutoImportNewModels.Value;
        }

        if (syncScheduleChanged)
        {
            if (existing.SyncMode == SyncMode.Automatic)
            {
                var defaultIntervalMinutes = await repository.GetDefaultSyncIntervalMinutesAsync(cancellationToken);
                var referenceUtc = existing.LastSyncAt ?? DateTime.UtcNow;
                existing.NextSyncAt = Services.FederationSyncScheduleCalculator.CalculateNextSyncAt(
                    referenceUtc,
                    existing.SyncInterval,
                    defaultIntervalMinutes);
            }
            else
            {
                existing.NextSyncAt = null;
            }
        }

        var userIdClaim = httpContextAccessor.HttpContext?.User.FindFirstValue(ClaimTypes.NameIdentifier);
        if (string.IsNullOrEmpty(userIdClaim))
        {
            return new UnauthorizedObjectResult("User is not authenticated");
        }

        existing.UpdatedById = Guid.Parse(userIdClaim);
        existing.UpdatedAt = DateTime.UtcNow;

        var updated = await repository.UpdateFederatedInstanceAsync(existing, cancellationToken);
        return new OkObjectResult(new UpdateFederatedInstanceResponse
        {
            Id = updated.Id,
            Name = updated.Name,
            BaseUrl = updated.BaseUrl,
            Status = updated.Status.ToString(),
            Description = updated.Description,
            IsEnabled = updated.IsEnabled,
            SyncMode = updated.SyncMode.ToString(),
            SyncInterval = updated.SyncInterval?.ToString(),
            AutoImportNewModels = updated.AutoImportNewModels,
            LastSyncAt = updated.LastSyncAt,
            NextSyncAt = updated.NextSyncAt,
            UpdatedAt = updated.UpdatedAt
        });
    }
}
