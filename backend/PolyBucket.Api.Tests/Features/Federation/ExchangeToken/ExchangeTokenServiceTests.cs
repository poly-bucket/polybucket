using System;
using System.Collections.Generic;
using System.Threading;
using System.Threading.Tasks;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Configuration;
using Moq;
using PolyBucket.Api.Features.Federation.ExchangeToken.Domain;
using PolyBucket.Api.Features.Federation.ExchangeToken.Http;
using PolyBucket.Api.Features.Federation.ExchangeToken.Repository;
using PolyBucket.Api.Features.Federation.Services;
using PolyBucket.Database.Entities.Federation;
using PolyBucket.Database.Persistence;
using Shouldly;
using Xunit;

namespace PolyBucket.Api.Tests.Features.Federation.ExchangeToken;

public class ExchangeTokenServiceTests
{
    private const string LocalSecret = "local-federation-secret-key-at-least-32-chars-0001";
    private const string RemoteSecret = "remote-federation-secret-key-at-least-32-chars-0002";

    [Fact(DisplayName = "Exchange stores a peer token signed with a different secret, marks the peer Active, and returns TokenExchanged.")]
    public async Task ExchangeToken_ForeignSignedTheirToken_StoresBothTokensAndActivatesPeer()
    {
        // Arrange
        var (service, context, localTokenService, handshake) = CreateService();
        var remoteTokenService = CreateTokenService(RemoteSecret);
        var remotePeerId = Guid.NewGuid();
        var theirToken = await remoteTokenService.GenerateTokenAsync(
            remotePeerId,
            remotePeerId,
            "https://site-a.example.com",
            90);

        // Act
        var result = await service.ExchangeTokenAsync(new ExchangeTokenRequest
        {
            HandshakeId = handshake.Id,
            HandshakeToken = handshake.HandshakeToken!,
            InstanceName = "Site A",
            TheirToken = theirToken
        });

        // Assert
        var ok = result.Result.ShouldBeOfType<OkObjectResult>();
        var body = ok.Value.ShouldBeOfType<ExchangeTokenResponse>();
        body.Status.ShouldBe(HandshakeStatus.TokenExchanged.ToString());
        body.OurToken.ShouldNotBeNullOrWhiteSpace();

        var savedHandshake = await context.FederationHandshakes.SingleAsync(h => h.Id == handshake.Id);
        savedHandshake.Status.ShouldBe(HandshakeStatus.TokenExchanged);

        var savedInstance = await context.FederatedInstances.SingleAsync(i => i.Id == body.InstanceId);
        savedInstance.Status.ShouldBe(FederationStatus.Active);
        savedInstance.OurToken.ShouldNotBeNullOrWhiteSpace();
        savedInstance.OurTokenExpiry.ShouldNotBeNull();
        savedInstance.TheirToken.ShouldNotBeNullOrWhiteSpace();
        savedInstance.TheirTokenExpiry.ShouldNotBeNull();

        (await localTokenService.DecryptTokenAsync(savedInstance.OurToken!)).ShouldBe(body.OurToken);
        (await localTokenService.DecryptTokenAsync(savedInstance.TheirToken!)).ShouldBe(theirToken);
    }

    [Fact(DisplayName = "Exchange without TheirToken leaves the peer Pending and handshake Accepted.")]
    public async Task ExchangeToken_WithoutTheirToken_LeavesPeerPendingAndHandshakeAccepted()
    {
        // Arrange
        var (service, context, _, handshake) = CreateService();

        // Act
        var result = await service.ExchangeTokenAsync(new ExchangeTokenRequest
        {
            HandshakeId = handshake.Id,
            HandshakeToken = handshake.HandshakeToken!,
            InstanceName = "Site A",
            TheirToken = null
        });

        // Assert
        var ok = result.Result.ShouldBeOfType<OkObjectResult>();
        var body = ok.Value.ShouldBeOfType<ExchangeTokenResponse>();
        body.Status.ShouldBe(HandshakeStatus.Accepted.ToString());
        body.Message.ShouldBe("Token sent. Awaiting remote instance token.");
        body.OurToken.ShouldNotBeNullOrWhiteSpace();

        var savedHandshake = await context.FederationHandshakes.SingleAsync(h => h.Id == handshake.Id);
        savedHandshake.Status.ShouldBe(HandshakeStatus.Accepted);

        var savedInstance = await context.FederatedInstances.SingleAsync(i => i.Id == body.InstanceId);
        savedInstance.Status.ShouldBe(FederationStatus.Pending);
        savedInstance.OurToken.ShouldNotBeNullOrWhiteSpace();
        savedInstance.TheirToken.ShouldBeNull();
    }

    [Fact(DisplayName = "Exchange links handshake to an existing peer when the remote instance already exists.")]
    public async Task ExchangeToken_ExistingPeer_SetsHandshakeInstanceId()
    {
        // Arrange
        var (service, context, localTokenService, handshake) = CreateService();
        var existingPeer = new FederatedInstance
        {
            Id = Guid.NewGuid(),
            Name = "Existing Peer",
            BaseUrl = "https://site-a.example.com",
            Status = FederationStatus.Active,
            IsEnabled = true,
            CreatedById = Guid.Empty,
            CreatedAt = DateTime.UtcNow
        };
        context.FederatedInstances.Add(existingPeer);
        await context.SaveChangesAsync();

        var theirToken = await localTokenService.GenerateTokenAsync(
            Guid.NewGuid(),
            Guid.NewGuid(),
            "https://site-a.example.com",
            90);

        // Act
        var result = await service.ExchangeTokenAsync(new ExchangeTokenRequest
        {
            HandshakeId = handshake.Id,
            HandshakeToken = handshake.HandshakeToken!,
            InstanceName = "Site A",
            TheirToken = theirToken
        });

        // Assert
        result.Result.ShouldBeOfType<OkObjectResult>();
        var savedHandshake = await context.FederationHandshakes.SingleAsync(h => h.Id == handshake.Id);
        savedHandshake.InitiatorInstanceId.ShouldBe(existingPeer.Id);
    }

    [Fact(DisplayName = "Exchange returns 400 when TheirToken cannot be parsed for an expiration.")]
    public async Task ExchangeToken_UnreadableTheirToken_ReturnsBadRequest()
    {
        // Arrange
        var (service, context, _, handshake) = CreateService();

        // Act
        var result = await service.ExchangeTokenAsync(new ExchangeTokenRequest
        {
            HandshakeId = handshake.Id,
            HandshakeToken = handshake.HandshakeToken!,
            InstanceName = "Site A",
            TheirToken = "not-a-valid-jwt"
        });

        // Assert
        result.Result.ShouldBeOfType<BadRequestObjectResult>();

        var savedHandshake = await context.FederationHandshakes.SingleAsync(h => h.Id == handshake.Id);
        savedHandshake.Status.ShouldBe(HandshakeStatus.Accepted);
    }

    private static (
        ExchangeTokenService Service,
        PolyBucketDbContext Context,
        FederationTokenService TokenService,
        FederationHandshake Handshake) CreateService()
    {
        var options = new DbContextOptionsBuilder<PolyBucketDbContext>()
            .UseInMemoryDatabase(Guid.NewGuid().ToString())
            .Options;
        var context = new PolyBucketDbContext(options);

        var handshake = new FederationHandshake
        {
            Id = Guid.NewGuid(),
            InitiatorUrl = "https://site-a.example.com",
            ResponderUrl = "https://site-b.example.com",
            Status = HandshakeStatus.Accepted,
            HandshakeToken = "handshake-token-123",
            ExpiresAt = DateTime.UtcNow.AddHours(24),
            CreatedById = Guid.Empty,
            CreatedAt = DateTime.UtcNow
        };
        context.FederationHandshakes.Add(handshake);
        context.SaveChanges();

        var repository = new ExchangeTokenRepository(context);
        var tokenService = CreateTokenService(LocalSecret);

        var identity = new Mock<IFederationInstanceIdentity>();
        identity.Setup(i => i.GetSnapshotAsync(It.IsAny<CancellationToken>()))
            .ReturnsAsync(new FederationInstanceIdentitySnapshot(
                Guid.NewGuid(),
                "Site B",
                "",
                "",
                "https://site-b.example.com",
                true));

        var service = new ExchangeTokenService(
            repository,
            tokenService,
            identity.Object);

        return (service, context, tokenService, handshake);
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
}
