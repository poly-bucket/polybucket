using System.Net;
using System.Net.Http.Json;
using Microsoft.EntityFrameworkCore;
using PolyBucket.Database.Entities.Federation;
using PolyBucket.Api.Features.Federation.GetHandshakeHistory.Http;
using Shouldly;

namespace PolyBucket.Api.Tests.Features.Federation.ExchangeToken;

[Collection("TestCollection")]
public class ExchangeTokenIntegrationTests : FederationIntegrationTest
{
    public ExchangeTokenIntegrationTests(TestCollectionFixture testFixture) : base(testFixture)
    {
    }

    [Fact(DisplayName = "When federation is off, POST exchange-token returns Forbidden.")]
    public async Task Exchange_FederationOff_Returns403()
    {
        // Arrange
        await ResetStateAsync();
        await EnableFederationAsync(enabled: false);
        using var client = Factory.CreateClient();

        // Act
        var response = await client.PostAsJsonAsync("/api/federation/handshake/exchange-token", Body(Guid.NewGuid(), "token"));

        // Assert
        response.StatusCode.ShouldBe(HttpStatusCode.Forbidden);
    }

    [Fact(DisplayName = "When the handshake id or token is missing, POST exchange-token returns Bad Request.")]
    public async Task Exchange_MissingFields_Return400()
    {
        // Arrange
        await ResetStateAsync();
        await EnableFederationAsync();
        using var client = Factory.CreateClient();

        // Act
        var missingId = await client.PostAsJsonAsync("/api/federation/handshake/exchange-token", Body(Guid.Empty, "token"));
        var missingToken = await client.PostAsJsonAsync("/api/federation/handshake/exchange-token", Body(Guid.NewGuid(), " "));

        // Assert
        missingId.StatusCode.ShouldBe(HttpStatusCode.BadRequest);
        missingToken.StatusCode.ShouldBe(HttpStatusCode.BadRequest);
    }

    [Fact(DisplayName = "When the handshake does not exist, POST exchange-token returns Not Found.")]
    public async Task Exchange_UnknownHandshake_Returns404()
    {
        // Arrange
        await ResetStateAsync();
        await EnableFederationAsync();
        using var client = Factory.CreateClient();

        // Act
        var response = await client.PostAsJsonAsync("/api/federation/handshake/exchange-token", Body(Guid.NewGuid(), "token"));

        // Assert
        response.StatusCode.ShouldBe(HttpStatusCode.NotFound);
    }

    [Fact(DisplayName = "When the handshake token is wrong, POST exchange-token returns Unauthorized.")]
    public async Task Exchange_BadToken_Returns401()
    {
        // Arrange
        await ResetStateAsync();
        await EnableFederationAsync();
        var handshake = await SeedHandshakeAsync(DateTime.UtcNow.AddHours(1));
        using var client = Factory.CreateClient();

        // Act
        var response = await client.PostAsJsonAsync(
            "/api/federation/handshake/exchange-token",
            Body(handshake.Id, "wrong-token"));

        // Assert
        response.StatusCode.ShouldBe(HttpStatusCode.Unauthorized);
    }

    [Fact(DisplayName = "When the handshake is expired, POST exchange-token returns Unauthorized.")]
    public async Task Exchange_Expired_Returns401()
    {
        // Arrange
        await ResetStateAsync();
        await EnableFederationAsync();
        var handshake = await SeedHandshakeAsync(DateTime.UtcNow.AddMinutes(-5));
        using var client = Factory.CreateClient();

        // Act
        var response = await client.PostAsJsonAsync(
            "/api/federation/handshake/exchange-token",
            Body(handshake.Id, handshake.HandshakeToken!));

        // Assert
        response.StatusCode.ShouldBe(HttpStatusCode.Unauthorized);
        DbContext.ChangeTracker.Clear();
        (await DbContext.FederationHandshakes.SingleAsync()).Status.ShouldBe(HandshakeStatus.Expired);
    }

    [Fact(DisplayName = "When TheirToken is a valid JWT, exchange activates the peer and stores both tokens.")]
    public async Task Exchange_ValidForeignToken_ActivatesPeer()
    {
        // Arrange
        await ResetStateAsync();
        await EnableFederationAsync();
        var handshake = await SeedHandshakeAsync(DateTime.UtcNow.AddHours(1));
        var theirToken = await CreatePeerTokenAsync(Guid.NewGuid());
        using var client = Factory.CreateClient();

        // Act
        var response = await client.PostAsJsonAsync(
            "/api/federation/handshake/exchange-token",
            Body(handshake.Id, handshake.HandshakeToken!, theirToken));

        // Assert
        response.StatusCode.ShouldBe(HttpStatusCode.OK);
        DbContext.ChangeTracker.Clear();
        var savedHandshake = await DbContext.FederationHandshakes.SingleAsync();
        savedHandshake.Status.ShouldBe(HandshakeStatus.TokenExchanged);
        var peer = await DbContext.FederatedInstances.SingleAsync();
        peer.Status.ShouldBe(FederationStatus.Active);
        peer.OurToken.ShouldNotBeNullOrWhiteSpace();
        peer.TheirToken.ShouldNotBeNullOrWhiteSpace();

        var (adminClient, _) = await AdminClientWithUser("exchange-history-admin@test.com");
        var historyResponse = await adminClient.GetAsync("/api/federation/handshakes");
        historyResponse.StatusCode.ShouldBe(HttpStatusCode.OK);
        var history = await ReadAsync<List<FederationHandshakeHistoryItemDto>>(historyResponse);
        history.Count.ShouldBe(1);
        history[0].Status.ShouldBe(HandshakeStatus.TokenExchanged.ToString());
        history[0].Direction.ShouldBe("Inbound");
    }

    private async Task<FederationHandshake> SeedHandshakeAsync(DateTime expiresAt)
    {
        var handshake = new FederationHandshake
        {
            Id = Guid.NewGuid(),
            InitiatorUrl = "https://remote.example.com",
            ResponderUrl = PublicBaseUrl,
            Status = HandshakeStatus.Accepted,
            HandshakeToken = "handshake-token",
            ExpiresAt = expiresAt,
            CreatedById = Guid.Empty,
            CreatedAt = DateTime.UtcNow
        };
        DbContext.FederationHandshakes.Add(handshake);
        await DbContext.SaveChangesAsync();
        return handshake;
    }

    private static object Body(Guid handshakeId, string handshakeToken, string? theirToken = null) => new
    {
        handshakeId,
        handshakeToken,
        instanceName = "Remote",
        theirToken
    };
}
