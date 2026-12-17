using System.Net.Http.Json;
using System.Text.Json;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using PolyBucket.Api.Features.Federation.ExchangeToken.Http;
using PolyBucket.Api.Features.Federation.InitiateHandshake.Http;
using PolyBucket.Api.Features.Federation.Services;
using PolyBucket.Api.Features.Federation.StartHandshake.Http;
using PolyBucket.Api.Features.Federation.StartHandshake.Repository;
using PolyBucket.Database.Entities.Federation;

namespace PolyBucket.Api.Features.Federation.StartHandshake.Domain;

public interface IStartHandshakeService
{
    Task<ActionResult<StartHandshakeResponse>> StartAsync(StartHandshakeRequest request, CancellationToken cancellationToken = default);
}

public class StartHandshakeService(
    IStartHandshakeRepository repository,
    IFederationInstanceIdentity instanceIdentity,
    IFederationWellKnownClient wellKnownClient,
    FederationRemoteUrlPolicy urlPolicy,
    IFederationTokenService tokenService,
    IHttpClientFactory httpClientFactory) : IStartHandshakeService
{
    public async Task<ActionResult<StartHandshakeResponse>> StartAsync(
        StartHandshakeRequest request,
        CancellationToken cancellationToken = default)
    {
        if (string.IsNullOrWhiteSpace(request.RemoteUrl))
        {
            return new BadRequestObjectResult("Remote URL is required");
        }

        if (string.IsNullOrWhiteSpace(request.RemoteInviteCode))
        {
            return new BadRequestObjectResult("Remote invite code is required");
        }

        if (!Uri.TryCreate(request.RemoteUrl, UriKind.Absolute, out var remoteUri) ||
            remoteUri.Scheme != Uri.UriSchemeHttps)
        {
            return new BadRequestObjectResult("Remote URL must be a valid HTTPS URL");
        }

        if (!urlPolicy.IsAllowed(remoteUri))
        {
            return new BadRequestObjectResult("Remote URL is not allowed");
        }

        var remoteBase = request.RemoteUrl.TrimEnd('/');
        var identity = await instanceIdentity.GetSnapshotAsync(cancellationToken);
        if (!identity.IsReadyForPeering)
        {
            return new ObjectResult("This instance is not ready for federation peering.")
            {
                StatusCode = StatusCodes.Status503ServiceUnavailable
            };
        }

        var remoteDocument = await wellKnownClient.FetchAsync(remoteBase, cancellationToken);
        if (!remoteDocument.IsValid)
        {
            var detail = string.IsNullOrWhiteSpace(remoteDocument.ErrorMessage)
                ? "Could not verify remote instance as a valid PolyBucket instance"
                : $"Could not verify remote instance as a valid PolyBucket instance ({remoteDocument.ErrorMessage})";
            return new UnprocessableEntityObjectResult(detail);
        }

        var httpClient = httpClientFactory.CreateClient(FederationWellKnownClient.HttpClientName);
        httpClient.Timeout = TimeSpan.FromSeconds(30);

        var initiateBody = new InitiateHandshakeRequest
        {
            InitiatorUrl = identity.BaseUrl,
            InitiatorName = identity.InstanceName,
            InviteCode = request.RemoteInviteCode.Trim()
        };

        using var initiateResponse = await httpClient.PostAsJsonAsync(
            $"{remoteBase}/federation/handshake/initiate",
            initiateBody,
            cancellationToken);

        if (!initiateResponse.IsSuccessStatusCode)
        {
            return new UnprocessableEntityObjectResult("Remote instance rejected the handshake");
        }

        var initiate = await ReadPeerJsonAsync<InitiateHandshakeResponse>(initiateResponse, cancellationToken);
        if (initiate == null || initiate.HandshakeId == Guid.Empty || string.IsNullOrWhiteSpace(initiate.HandshakeToken))
        {
            return new UnprocessableEntityObjectResult("Invalid handshake response from remote instance");
        }

        var localPeer = await GetOrCreateLocalPeerAsync(remoteBase, request.RemoteName ?? initiate.ResponderName, cancellationToken);

        var ourToken = await tokenService.GenerateTokenAsync(localPeer.Id, localPeer.Id, identity.BaseUrl, 90);

        var exchangeBody = new ExchangeTokenRequest
        {
            HandshakeId = initiate.HandshakeId,
            HandshakeToken = initiate.HandshakeToken,
            InstanceName = identity.InstanceName,
            TheirToken = ourToken
        };

        using var exchangeResponse = await httpClient.PostAsJsonAsync(
            $"{remoteBase}/federation/handshake/exchange-token",
            exchangeBody,
            cancellationToken);

        if (!exchangeResponse.IsSuccessStatusCode)
        {
            return new UnprocessableEntityObjectResult("Remote instance failed token exchange");
        }

        var exchange = await ReadPeerJsonAsync<ExchangeTokenResponse>(exchangeResponse, cancellationToken);
        if (exchange == null || string.IsNullOrWhiteSpace(exchange.OurToken))
        {
            return new UnprocessableEntityObjectResult("Invalid token exchange response from remote instance");
        }

        if (!string.Equals(exchange.Status, HandshakeStatus.TokenExchanged.ToString(), StringComparison.OrdinalIgnoreCase))
        {
            return new UnprocessableEntityObjectResult("Remote instance did not complete token exchange");
        }

        localPeer.OurToken = await tokenService.EncryptTokenAsync(ourToken);
        localPeer.OurTokenExpiry = DateTime.UtcNow.AddDays(90);
        localPeer.TheirToken = await tokenService.EncryptTokenAsync(exchange.OurToken);
        localPeer.TheirTokenExpiry = exchange.TokenExpiry;
        localPeer.Status = FederationStatus.Active;
        localPeer.Name = request.RemoteName?.Trim() ?? initiate.ResponderName ?? localPeer.Name;

        await repository.Context.SaveChangesAsync(cancellationToken);

        return new OkObjectResult(new StartHandshakeResponse
        {
            InstanceId = localPeer.Id,
            RemoteUrl = localPeer.BaseUrl,
            RemoteName = localPeer.Name,
            Status = exchange.Status,
            Message = exchange.Message
        });
    }

    private async Task<FederatedInstance> GetOrCreateLocalPeerAsync(
        string remoteBase,
        string? remoteName,
        CancellationToken cancellationToken)
    {
        var existing = await repository.Context.FederatedInstances
            .FirstOrDefaultAsync(i => i.BaseUrl == remoteBase, cancellationToken);

        if (existing != null)
        {
            return existing;
        }

        var peer = new FederatedInstance
        {
            Id = Guid.NewGuid(),
            Name = string.IsNullOrWhiteSpace(remoteName) ? "Remote Instance" : remoteName.Trim(),
            BaseUrl = remoteBase,
            Status = FederationStatus.Pending,
            IsEnabled = true,
            CreatedById = Guid.Empty,
            CreatedAt = DateTime.UtcNow
        };
        repository.Context.FederatedInstances.Add(peer);
        await repository.Context.SaveChangesAsync(cancellationToken);
        return peer;
    }

// this absolutely sucks lmao
    private static async Task<T?> ReadPeerJsonAsync<T>(HttpResponseMessage response, CancellationToken cancellationToken)
        where T : class
    {
        try
        {
            return await response.Content.ReadFromJsonAsync<T>(cancellationToken);
        }
        catch (Exception ex) when (ex is JsonException or NotSupportedException)
        {
            return null;
        }
    }
}