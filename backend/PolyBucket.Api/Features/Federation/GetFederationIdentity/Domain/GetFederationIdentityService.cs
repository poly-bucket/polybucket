using Microsoft.AspNetCore.Mvc;
using PolyBucket.Api.Features.Federation.GetFederationIdentity.Http;
using PolyBucket.Api.Features.Federation.Services;
using PolyBucket.Api.Features.SystemSettings.Services;

namespace PolyBucket.Api.Features.Federation.GetFederationIdentity.Domain;

public interface IGetFederationIdentityService
{
    Task<ActionResult<FederationIdentityResponse>> GetIdentityAsync(CancellationToken cancellationToken = default);
}

public class GetFederationIdentityService(
    ISiteFederationPolicy federationPolicy,
    IFederationInstanceIdentity instanceIdentity) : IGetFederationIdentityService
{
    public async Task<ActionResult<FederationIdentityResponse>> GetIdentityAsync(CancellationToken cancellationToken = default)
    {
        var policy = await federationPolicy.GetSnapshotAsync(cancellationToken);
        var identity = await instanceIdentity.GetSnapshotAsync(cancellationToken);
        return new OkObjectResult(new FederationIdentityResponse
        {
            Software = "PolyBucket",
            InstanceId = policy.SystemSetupId,
            InstanceName = identity.InstanceName,
            FederationEnabled = policy.IsEnabled && identity.IsReadyForPeering
        });
    }
}