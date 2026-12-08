using Microsoft.AspNetCore.Mvc;
using PolyBucket.Api.Features.Federation.GetFederationHealth.Http;
using PolyBucket.Api.Features.Federation.GetFederationHealth.Repository;
using PolyBucket.Api.Features.Federation.Services;

namespace PolyBucket.Api.Features.Federation.GetFederationHealth.Domain;

public interface IGetFederationHealthService
{
    Task<ActionResult<FederationHealthResponse>> GetFederationHealthAsync(Guid instanceId, CancellationToken cancellationToken = default);
}

public class GetFederationHealthService(
    IGetFederationHealthRepository repository,
    IFederationWellKnownClient wellKnownClient) : IGetFederationHealthService
{
    public async Task<ActionResult<FederationHealthResponse>> GetFederationHealthAsync(
        Guid instanceId,
        CancellationToken cancellationToken = default)
    {
        var instance = await repository.GetFederatedInstanceAsync(instanceId, cancellationToken);
        if (instance == null)
        {
            return new NotFoundObjectResult($"Federated instance with ID {instanceId} not found");
        }

        var startTime = DateTime.UtcNow;
        var wellKnown = await wellKnownClient.FetchAsync(instance.BaseUrl, cancellationToken);
        var responseTime = (DateTime.UtcNow - startTime).TotalMilliseconds;
        return new OkObjectResult(new FederationHealthResponse
        {
            InstanceId = instance.Id,
            InstanceName = instance.Name,
            BaseUrl = instance.BaseUrl,
            Status = instance.Status.ToString(),
            IsEnabled = instance.IsEnabled,
            IsReachable = wellKnown.IsValid,
            ResponseTimeMs = (int)responseTime,
            LastSyncAt = instance.LastSyncAt,
            ErrorMessage = wellKnown.IsValid ? null : wellKnown.ErrorMessage,
            CheckedAt = DateTime.UtcNow
        });
    }
}