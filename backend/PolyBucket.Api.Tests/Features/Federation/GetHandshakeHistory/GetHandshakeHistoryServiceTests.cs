using System;
using System.Collections.Generic;
using System.Threading;
using System.Threading.Tasks;
using Moq;
using PolyBucket.Api.Features.Federation.GetHandshakeHistory.Domain;
using PolyBucket.Api.Features.Federation.GetHandshakeHistory.Repository;
using PolyBucket.Api.Features.Federation.Services;
using PolyBucket.Database.Entities.Federation;
using Shouldly;
using Xunit;

namespace PolyBucket.Api.Tests.Features.Federation.GetHandshakeHistory;

public class GetHandshakeHistoryServiceTests
{
    [Fact(DisplayName = "GetAllAsync maps outbound handshake with peer name from responder instance.")]
    public async Task GetAllAsync_OutboundHandshake_MapsPeerAndDirection()
    {
        // Arrange
        var peerId = Guid.NewGuid();
        var peer = new FederatedInstance
        {
            Id = peerId,
            Name = "Remote Node",
            BaseUrl = "https://remote.example.com",
            Status = FederationStatus.Active,
            IsEnabled = true,
            CreatedById = Guid.Empty,
            CreatedAt = DateTime.UtcNow
        };
        var handshake = new FederationHandshake
        {
            Id = Guid.NewGuid(),
            InitiatorUrl = "https://site-a.example.com",
            ResponderUrl = "https://remote.example.com",
            ResponderInstanceId = peerId,
            ResponderInstance = peer,
            Status = HandshakeStatus.TokenExchanged,
            ExpiresAt = DateTime.UtcNow.AddHours(24),
            CreatedAt = DateTime.UtcNow,
            CreatedById = Guid.Empty
        };
        var service = CreateService(
            new[] { handshake },
            localBaseUrl: "https://site-a.example.com");

        // Act
        var result = await service.GetAllAsync();

        // Assert
        result.Count.ShouldBe(1);
        var item = result[0];
        item.Direction.ShouldBe("Outbound");
        item.PeerUrl.ShouldBe("https://remote.example.com");
        item.PeerName.ShouldBe("Remote Node");
        item.Status.ShouldBe(nameof(HandshakeStatus.TokenExchanged));
        item.InitiatorUrl.ShouldBe("https://site-a.example.com");
    }

    [Fact(DisplayName = "GetAllAsync maps inbound handshake and falls back peer name to URL.")]
    public async Task GetAllAsync_InboundHandshake_FallsBackPeerNameToUrl()
    {
        // Arrange
        var handshake = new FederationHandshake
        {
            Id = Guid.NewGuid(),
            InitiatorUrl = "https://remote.example.com",
            ResponderUrl = "https://site-b.example.com",
            Status = HandshakeStatus.Accepted,
            ExpiresAt = DateTime.UtcNow.AddHours(24),
            CreatedAt = DateTime.UtcNow,
            CreatedById = Guid.Empty
        };
        var service = CreateService(
            new[] { handshake },
            localBaseUrl: "https://site-b.example.com");

        // Act
        var result = await service.GetAllAsync();

        // Assert
        result.Count.ShouldBe(1);
        var item = result[0];
        item.Direction.ShouldBe("Inbound");
        item.PeerUrl.ShouldBe("https://remote.example.com");
        item.PeerName.ShouldBe("https://remote.example.com");
        item.Status.ShouldBe(nameof(HandshakeStatus.Accepted));
    }

    [Fact(DisplayName = "GetAllAsync preserves repository ordering.")]
    public async Task GetAllAsync_PreservesNewestFirstOrder()
    {
        // Arrange
        var older = new FederationHandshake
        {
            Id = Guid.NewGuid(),
            InitiatorUrl = "https://site-a.example.com",
            ResponderUrl = "https://older.example.com",
            Status = HandshakeStatus.Failed,
            ExpiresAt = DateTime.UtcNow.AddHours(24),
            CreatedAt = DateTime.UtcNow.AddHours(-2),
            CreatedById = Guid.Empty
        };
        var newer = new FederationHandshake
        {
            Id = Guid.NewGuid(),
            InitiatorUrl = "https://site-a.example.com",
            ResponderUrl = "https://newer.example.com",
            Status = HandshakeStatus.TokenExchanged,
            ExpiresAt = DateTime.UtcNow.AddHours(24),
            CreatedAt = DateTime.UtcNow,
            CreatedById = Guid.Empty
        };
        var service = CreateService(
            new[] { newer, older },
            localBaseUrl: "https://site-a.example.com");

        // Act
        var result = await service.GetAllAsync();

        // Assert
        result.Count.ShouldBe(2);
        result[0].PeerUrl.ShouldBe("https://newer.example.com");
        result[1].PeerUrl.ShouldBe("https://older.example.com");
    }

    private static GetHandshakeHistoryService CreateService(
        IReadOnlyList<FederationHandshake> handshakes,
        string localBaseUrl)
    {
        var repository = new Mock<IGetHandshakeHistoryRepository>();
        repository.Setup(r => r.GetAllAsync(It.IsAny<CancellationToken>()))
            .ReturnsAsync(handshakes);

        var identity = new Mock<IFederationInstanceIdentity>();
        identity.Setup(i => i.GetSnapshotAsync(It.IsAny<CancellationToken>()))
            .ReturnsAsync(new FederationInstanceIdentitySnapshot(
                Guid.NewGuid(),
                "Local",
                "",
                "",
                localBaseUrl,
                true));

        return new GetHandshakeHistoryService(repository.Object, identity.Object);
    }
}