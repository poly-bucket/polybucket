using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using PolyBucket.Api.Features.Federation.RegenerateFederationInviteCode.Http;
using PolyBucket.Api.Features.Federation.RegenerateFederationInviteCode.Repository;
using PolyBucket.Api.Features.Federation.Services;
using PolyBucket.Api.Features.SystemSettings.Services;

namespace PolyBucket.Api.Features.Federation.RegenerateFederationInviteCode.Domain;

public interface IRegenerateFederationInviteCodeService
{
    Task<ActionResult<RegenerateFederationInviteCodeResponse>> RegenerateAsync(CancellationToken cancellationToken = default);
}

public class RegenerateFederationInviteCodeService(
    IRegenerateFederationInviteCodeRepository repository,
    ISiteFederationPolicy federationPolicy) : IRegenerateFederationInviteCodeService
{
    public async Task<ActionResult<RegenerateFederationInviteCodeResponse>> RegenerateAsync(
        CancellationToken cancellationToken = default)
    {
        var policy = await federationPolicy.GetSnapshotAsync(cancellationToken);
        if (!policy.IsEnabled)
        {
            return new BadRequestObjectResult("Federation must be enabled to regenerate the invite code.");
        }

        var setup = await repository.Context.SystemSetups.FirstOrDefaultAsync(cancellationToken);
        if (setup == null)
        {
            return new NotFoundObjectResult("Site setup not found");
        }

        setup.FederationInviteCode = FederationInviteCodeUtility.Generate();
        await repository.Context.SaveChangesAsync(cancellationToken);
        federationPolicy.Invalidate();

        return new OkObjectResult(new RegenerateFederationInviteCodeResponse
        {
            FederationInviteCode = setup.FederationInviteCode
        });
    }
}