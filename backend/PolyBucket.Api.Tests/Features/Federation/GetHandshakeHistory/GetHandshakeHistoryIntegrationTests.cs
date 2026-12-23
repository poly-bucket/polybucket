using System.Net;
using System.Text.Json;
using PolyBucket.Api.Features.Federation.GetHandshakeHistory.Http;
using PolyBucket.Api.Middleware;
using PolyBucket.Database.Entities.Federation;
using Shouldly;

namespace PolyBucket.Api.Tests.Features.Federation.GetHandshakeHistory;

[Collection("TestCollection")]
public class GetHandshakeHistoryIntegrationTests : FederationIntegrationTest
{
    public GetHandshakeHistoryIntegrationTests(TestCollectionFixture testFixture) : base(testFixture)
    {
    }

    [Fact(DisplayName = "When the caller is anonymous, GET handshake history returns Unauthorized.")]
    public async Task GetHistory_Anonymous_Returns401()
    {
        // Arrange
        await ResetStateAsync();
        await EnableFederationAsync(enabled: false);

        // Act
        var response = await Factory.CreateClient().GetAsync("/api/federation/handshakes");

        // Assert
        response.StatusCode.ShouldBe(HttpStatusCode.Unauthorized);
    }

    [Fact(DisplayName = "When the caller lacks system settings, GET handshake history returns Forbidden.")]
    public async Task GetHistory_User_Returns403()
    {
        // Arrange
        await ResetStateAsync();
        await EnableFederationAsync(enabled: false);
        using var client = await UserClient("handshake-history-user@test.com");

        // Act
        var response = await client.GetAsync("/api/federation/handshakes");

        // Assert
        response.StatusCode.ShouldBe(HttpStatusCode.Forbidden);
    }

    [Fact(DisplayName = "When federation is off, an admin GET handshake history still returns stored rows.")]
    public async Task GetHistory_FederationOff_Returns200()
    {
        // Arrange
        await ResetStateAsync();
        await EnableFederationAsync(enabled: false);
        await SeedHandshakeAsync();
        using var client = await AdminClient("handshake-history-admin@test.com");

        // Act
        var response = await client.GetAsync("/api/federation/handshakes");

        // Assert
        response.StatusCode.ShouldBe(HttpStatusCode.OK);
        var body = await ReadAsync<List<FederationHandshakeHistoryItemDto>>(response);
        body.Count.ShouldBe(1);
    }

    [Fact(DisplayName = "When no handshakes exist, GET handshake history returns an empty list.")]
    public async Task GetHistory_Empty_ReturnsEmptyList()
    {
        // Arrange
        await ResetStateAsync();
        await EnableFederationAsync();
        using var client = await AdminClient("handshake-history-empty@test.com");

        // Act
        var response = await client.GetAsync("/api/federation/handshakes");

        // Assert
        response.StatusCode.ShouldBe(HttpStatusCode.OK);
        var body = await ReadAsync<List<FederationHandshakeHistoryItemDto>>(response);
        body.ShouldBeEmpty();
    }

    [Fact(DisplayName = "When a handshake is stored, GET handshake history returns peer fields without secrets.")]
    public async Task GetHistory_Seeded_ReturnsMappedFieldsWithoutToken()
    {
        // Arrange
        await ResetStateAsync();
        await EnableFederationAsync();
        var handshake = await SeedHandshakeAsync();
        using var client = await AdminClient("handshake-history-seeded@test.com");

        // Act
        var response = await client.GetAsync("/api/federation/handshakes");

        // Assert
        response.StatusCode.ShouldBe(HttpStatusCode.OK);
        var raw = await response.Content.ReadAsStringAsync();
        raw.ShouldNotContain("handshakeToken");

        var body = JsonSerializer.Deserialize<List<FederationHandshakeHistoryItemDto>>(raw, JsonOptions)!;
        body.Count.ShouldBe(1);
        var item = body[0];
        item.Id.ShouldBe(handshake.Id);
        item.PeerUrl.ShouldBe(handshake.InitiatorUrl);
        item.Status.ShouldBe(HandshakeStatus.Accepted.ToString());
        item.InitiatorUrl.ShouldBe(handshake.InitiatorUrl);
        item.CreatedAt.ShouldNotBe(default);
    }

    [Fact(DisplayName = "When the site is private, anonymous GET handshake history returns Unauthorized with the site marker.")]
    public async Task GetHistory_PrivateSite_AnonymousReturns401()
    {
        // Arrange
        await ResetStateAsync();
        await EnableFederationAsync(enabled: false, allowPublicBrowsing: false);

        // Act
        var response = await Factory.CreateClient().GetAsync("/api/federation/handshakes");

        // Assert
        response.StatusCode.ShouldBe(HttpStatusCode.Unauthorized);
        response.Headers.GetValues(PrivateSiteAccessMiddleware.MarkerHeader).Single()
            .ShouldBe(PrivateSiteAccessMiddleware.MarkerValue);
    }

    private async Task<FederationHandshake> SeedHandshakeAsync()
    {
        var handshake = new FederationHandshake
        {
            Id = Guid.NewGuid(),
            InitiatorUrl = "https://remote.example.com",
            ResponderUrl = PublicBaseUrl,
            Status = HandshakeStatus.Accepted,
            HandshakeToken = "secret-handshake-token",
            ExpiresAt = DateTime.UtcNow.AddHours(24),
            CreatedById = Guid.Empty,
            CreatedAt = DateTime.UtcNow
        };
        DbContext.FederationHandshakes.Add(handshake);
        await DbContext.SaveChangesAsync();
        return handshake;
    }
}