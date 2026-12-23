using System;
using System.Collections.Generic;
using System.Net;
using System.Net.Http;
using System.Net.Http.Json;
using System.Text.Json;
using System.Threading;
using System.Threading.Tasks;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Configuration;
using Moq;
using PolyBucket.Api.Features.Federation.ExchangeToken.Http;
using PolyBucket.Api.Features.Federation.InitiateHandshake.Http;
using PolyBucket.Api.Features.Federation.Services;
using PolyBucket.Api.Features.Federation.StartHandshake.Domain;
using PolyBucket.Api.Features.Federation.StartHandshake.Http;
using PolyBucket.Api.Features.Federation.StartHandshake.Repository;
using PolyBucket.Database.Entities.Federation;
using PolyBucket.Database.Persistence;
using Shouldly;
using Xunit;

namespace PolyBucket.Api.Tests.Features.Federation.StartHandshake;

public class StartHandshakeServiceTests
{
    private const string LocalSecret = "local-start-handshake-secret-at-least-32-chars-01";
    private const string RemoteSecret = "remote-start-handshake-secret-at-least-32-chars-02";

    [Fact(DisplayName = "Start sends our minted token as TheirToken and saves both encrypted tokens when remote returns TokenExchanged.")]
    public async Task Start_WhenExchangeReturnsTokenExchanged_SendsTheirTokenAndPersistsBothTokensAndActive()
    {
        // Arrange
        var remoteTokenService = CreateTokenService(RemoteSecret);
        var remoteToken = await remoteTokenService.GenerateTokenAsync(
            Guid.NewGuid(),
            Guid.NewGuid(),
            "https://site-b.example.com",
            90);
        var remoteExpiry = DateTime.UtcNow.AddDays(90);

        var handler = new StubHandler(new ExchangeTokenResponse
        {
            OurToken = remoteToken,
            TokenExpiry = remoteExpiry,
            Status = HandshakeStatus.TokenExchanged.ToString(),
            InstanceId = Guid.NewGuid(),
            Message = "Token exchange complete. Proceed to catalog sharing."
        });

        var (service, context, localTokenService) = CreateService(handler);

        // Act
        var result = await service.StartAsync(new StartHandshakeRequest
        {
            RemoteUrl = "https://site-b.example.com",
            RemoteInviteCode = "invite-code-123"
        });

        // Assert
        var ok = result.Result.ShouldBeOfType<OkObjectResult>();
        var body = ok.Value.ShouldBeOfType<StartHandshakeResponse>();
        body.Status.ShouldBe(HandshakeStatus.TokenExchanged.ToString());

        handler.CapturedExchangeRequest.ShouldNotBeNull();
        handler.CapturedExchangeRequest!.TheirToken.ShouldNotBeNullOrWhiteSpace();

        var peer = await context.FederatedInstances.SingleAsync(i => i.Id == body.InstanceId);
        peer.Status.ShouldBe(FederationStatus.Active);
        peer.OurToken.ShouldNotBeNullOrWhiteSpace();
        peer.OurTokenExpiry.ShouldNotBeNull();
        peer.TheirToken.ShouldNotBeNullOrWhiteSpace();
        peer.TheirTokenExpiry.ShouldBe(remoteExpiry);

        var decryptedOurToken = await localTokenService.DecryptTokenAsync(peer.OurToken!);
        decryptedOurToken.ShouldBe(handler.CapturedExchangeRequest.TheirToken);
        (await localTokenService.ValidateTokenAsync(decryptedOurToken, peer.Id)).ShouldBeTrue();
        (await localTokenService.DecryptTokenAsync(peer.TheirToken!)).ShouldBe(remoteToken);

        var localHandshake = await context.FederationHandshakes.SingleAsync();
        localHandshake.Status.ShouldBe(HandshakeStatus.TokenExchanged);
        localHandshake.ResponderInstanceId.ShouldBe(peer.Id);
        localHandshake.CompletedAt.ShouldNotBeNull();
        localHandshake.HandshakeToken.ShouldBeNull();
    }

    [Fact(DisplayName = "Start returns 422 and leaves the local peer Pending without tokens when remote status stays Accepted.")]
    public async Task Start_WhenExchangeReturnsAccepted_Returns422AndLeavesPeerPendingWithoutTokens()
    {
        // Arrange
        var remoteTokenService = CreateTokenService(RemoteSecret);
        var remoteToken = await remoteTokenService.GenerateTokenAsync(
            Guid.NewGuid(),
            Guid.NewGuid(),
            "https://site-b.example.com",
            90);

        var handler = new StubHandler(new ExchangeTokenResponse
        {
            OurToken = remoteToken,
            TokenExpiry = DateTime.UtcNow.AddDays(90),
            Status = HandshakeStatus.Accepted.ToString(),
            InstanceId = Guid.NewGuid(),
            Message = "Token sent. Awaiting remote instance token."
        });

        var (service, context, _) = CreateService(handler);

        // Act
        var result = await service.StartAsync(new StartHandshakeRequest
        {
            RemoteUrl = "https://site-b.example.com",
            RemoteInviteCode = "invite-code-123"
        });

        // Assert
        result.Result.ShouldBeOfType<UnprocessableEntityObjectResult>();

        var peer = await context.FederatedInstances.SingleAsync(i => i.BaseUrl == "https://site-b.example.com");
        peer.Status.ShouldBe(FederationStatus.Pending);
        peer.OurToken.ShouldBeNull();
        peer.OurTokenExpiry.ShouldBeNull();
        peer.TheirToken.ShouldBeNull();
        peer.TheirTokenExpiry.ShouldBeNull();

        var localHandshake = await context.FederationHandshakes.SingleAsync();
        localHandshake.Status.ShouldBe(HandshakeStatus.Failed);
        localHandshake.ErrorMessage.ShouldNotBeNullOrWhiteSpace();
    }

    [Theory(DisplayName = "Start returns 400 and stores no peer when the remote URL is internal.")]
    [InlineData("https://127.0.0.1")]
    [InlineData("https://10.0.0.8")]
    [InlineData("https://192.168.1.20")]
    [InlineData("https://169.254.169.254")]
    [InlineData("https://localhost")]
    [InlineData("https://[::1]")]
    public async Task Start_InternalRemoteUrl_ReturnsBadRequestAndStoresNoPeer(string remoteUrl)
    {
        // Arrange
        var handler = new StubHandler(new ExchangeTokenResponse());
        var (service, context, _) = CreateService(handler);

        // Act
        var result = await service.StartAsync(new StartHandshakeRequest
        {
            RemoteUrl = remoteUrl,
            RemoteInviteCode = "invite-code-123"
        });

        // Assert
        var badRequest = result.Result.ShouldBeOfType<BadRequestObjectResult>();
        badRequest.Value.ShouldBe("Remote URL is not allowed");
        handler.CapturedExchangeRequest.ShouldBeNull();
        (await context.FederatedInstances.CountAsync()).ShouldBe(0);
    }

    [Fact(DisplayName = "Start returns 400 when the remote URL uses HTTP.")]
    public async Task Start_HttpRemoteUrl_ReturnsBadRequest()
    {
        // Arrange
        var handler = new StubHandler(new ExchangeTokenResponse());
        var (service, context, _) = CreateService(handler);

        // Act
        var result = await service.StartAsync(new StartHandshakeRequest
        {
            RemoteUrl = "http://site-b.example.com",
            RemoteInviteCode = "invite-code-123"
        });

        // Assert
        var badRequest = result.Result.ShouldBeOfType<BadRequestObjectResult>();
        badRequest.Value.ShouldBe("Remote URL must be a valid HTTPS URL");
        (await context.FederatedInstances.CountAsync()).ShouldBe(0);
    }

    private static (
        StartHandshakeService Service,
        PolyBucketDbContext Context,
        FederationTokenService TokenService) CreateService(StubHandler handler, FederationRemoteUrlPolicy? urlPolicy = null)
    {
        var options = new DbContextOptionsBuilder<PolyBucketDbContext>()
            .UseInMemoryDatabase(Guid.NewGuid().ToString())
            .Options;
        var context = new PolyBucketDbContext(options);
        var repository = new StartHandshakeRepository(context);
        var tokenService = CreateTokenService(LocalSecret);

        var identity = new Mock<IFederationInstanceIdentity>();
        identity.Setup(i => i.GetSnapshotAsync(It.IsAny<CancellationToken>()))
            .ReturnsAsync(new FederationInstanceIdentitySnapshot(
                Guid.NewGuid(),
                "Site A",
                "",
                "",
                "https://site-a.example.com",
                true));

        var wellKnown = new Mock<IFederationWellKnownClient>();
        wellKnown.Setup(w => w.FetchAsync(It.IsAny<string>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync(new WellKnownFetchResult(true, null));

        var httpClient = new HttpClient(handler);
        var httpClientFactory = new SingleClientFactory(httpClient);

        var service = new StartHandshakeService(
            repository,
            identity.Object,
            wellKnown.Object,
            urlPolicy ?? new FederationRemoteUrlPolicy(),
            tokenService,
            httpClientFactory);

        return (service, context, tokenService);
    }

    private static FederationTokenService CreateTokenService(string jwtSecret)
    {
        var configuration = new ConfigurationBuilder()
            .AddInMemoryCollection(new Dictionary<string, string?>
            {
                ["AppSettings:Security:JwtSecret"] = jwtSecret
            })
            .Build();

        return new FederationTokenService(configuration);
    }

    private sealed class SingleClientFactory(HttpClient client) : IHttpClientFactory
    {
        public HttpClient CreateClient(string name)
        {
            name.ShouldBe(FederationWellKnownClient.HttpClientName);
            return client;
        }
    }

    private sealed class StubHandler(ExchangeTokenResponse exchangeResponse) : HttpMessageHandler
    {
        public ExchangeTokenRequest? CapturedExchangeRequest { get; private set; }

        protected override async Task<HttpResponseMessage> SendAsync(HttpRequestMessage request, CancellationToken cancellationToken)
        {
            if (request.RequestUri!.AbsolutePath == "/federation/handshake/initiate")
            {
                return new HttpResponseMessage(HttpStatusCode.OK)
                {
                    Content = JsonContent.Create(new InitiateHandshakeResponse
                    {
                        HandshakeId = Guid.NewGuid(),
                        Status = HandshakeStatus.Accepted.ToString(),
                        ResponderUrl = "https://site-b.example.com",
                        ResponderName = "Site B",
                        HandshakeToken = "handshake-token-abc",
                        ExpiresAt = DateTime.UtcNow.AddHours(24),
                        Message = "Handshake accepted. Proceed to token exchange."
                    })
                };
            }

            if (request.RequestUri.AbsolutePath == "/federation/handshake/exchange-token")
            {
                var raw = await request.Content!.ReadAsStringAsync(cancellationToken);
                CapturedExchangeRequest = JsonSerializer.Deserialize<ExchangeTokenRequest>(
                    raw,
                    new JsonSerializerOptions { PropertyNameCaseInsensitive = true });

                return new HttpResponseMessage(HttpStatusCode.OK)
                {
                    Content = JsonContent.Create(exchangeResponse)
                };
            }

            return new HttpResponseMessage(HttpStatusCode.NotFound);
        }
    }
}
