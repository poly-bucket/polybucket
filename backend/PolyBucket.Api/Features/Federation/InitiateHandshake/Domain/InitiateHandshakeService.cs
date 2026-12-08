using Microsoft.AspNetCore.Mvc;
using PolyBucket.Api.Features.Federation.InitiateHandshake.Http;
using PolyBucket.Database.Entities.Federation;
using PolyBucket.Api.Features.Federation.InitiateHandshake.Repository;
using PolyBucket.Api.Features.Federation.Services;
using PolyBucket.Api.Features.SystemSettings.Services;

namespace PolyBucket.Api.Features.Federation.InitiateHandshake.Domain;

public interface IInitiateHandshakeService
{
    Task<ActionResult<InitiateHandshakeResponse>> InitiateHandshakeAsync(InitiateHandshakeRequest request, CancellationToken cancellationToken = default);
}

public class InitiateHandshakeService(
    IInitiateHandshakeRepository repository,
    IFederationInstanceIdentity instanceIdentity,
    ISiteFederationPolicy federationPolicy,
    IFederationWellKnownClient wellKnownClient) : IInitiateHandshakeService
{
    private const string VerificationFailedMessage = "Could not verify remote instance as a valid PolyBucket instance";

    public async Task<ActionResult<InitiateHandshakeResponse>> InitiateHandshakeAsync(
        InitiateHandshakeRequest request,
        CancellationToken cancellationToken = default)
    {
        if (string.IsNullOrWhiteSpace(request.InitiatorUrl))
        {
            return new BadRequestObjectResult("Initiator URL is required");
        }

        if (string.IsNullOrWhiteSpace(request.InitiatorName))
        {
            return new BadRequestObjectResult("Initiator name is required");
        }

        if (string.IsNullOrWhiteSpace(request.InviteCode))
        {
            return new BadRequestObjectResult("Invite code is required");
        }

        if (!Uri.TryCreate(request.InitiatorUrl, UriKind.Absolute, out var initiatorUri) ||
            initiatorUri.Scheme != Uri.UriSchemeHttps)
        {
            return new BadRequestObjectResult("Initiator URL must be a valid HTTPS URL");
        }

        var policy = await federationPolicy.GetSnapshotAsync(cancellationToken);
        if (!FederationInviteCodeUtility.EqualsConstantTime(policy.FederationInviteCode, request.InviteCode))
        {
            return new UnprocessableEntityObjectResult(VerificationFailedMessage);
        }

        var wellKnown = await wellKnownClient.FetchAsync(request.InitiatorUrl, cancellationToken);
        if (!wellKnown.IsValid)
        {
            return new UnprocessableEntityObjectResult(VerificationFailedMessage);
        }

        var identity = await instanceIdentity.GetSnapshotAsync(cancellationToken);

        var handshake = new FederationHandshake
        {
            Id = Guid.NewGuid(),
            InitiatorUrl = request.InitiatorUrl.TrimEnd('/'),
            ResponderUrl = identity.BaseUrl,
            Status = HandshakeStatus.Accepted,
            HandshakeToken = Guid.NewGuid().ToString(),
            ExpiresAt = DateTime.UtcNow.AddHours(24),
            CreatedById = Guid.Empty,
            CreatedAt = DateTime.UtcNow
        };

        repository.Context.FederationHandshakes.Add(handshake);
        await repository.Context.SaveChangesAsync(cancellationToken);

        return new OkObjectResult(new InitiateHandshakeResponse
        {
            HandshakeId = handshake.Id,
            Status = "Accepted",
            ResponderUrl = handshake.ResponderUrl,
            ResponderName = identity.InstanceName,
            HandshakeToken = handshake.HandshakeToken,
            ExpiresAt = handshake.ExpiresAt,
            Message = "Handshake accepted. Proceed to token exchange."
        });
    }
}