using System.Net;
using System.Net.Http.Json;
using Microsoft.EntityFrameworkCore;
using PolyBucket.Api.Features.Federation.GetHandshakeHistory.Http;
using PolyBucket.Api.Features.Federation.StartHandshake.Http;
using PolyBucket.Database.Entities.Federation;
using Shouldly;

namespace PolyBucket.Api.Tests.Features.Federation.StartHandshake;

[Collection("TestCollection")]
public class StartHandshakeIntegrationTests : FederationIntegrationTest
{
    public StartHandshakeIntegrationTests(TestCollectionFixture testFixture) : base(testFixture)
    {
    }

    [Fact(DisplayName = "When the caller is anonymous, POST handshake start returns Unauthorized.")]
    public async Task Start_Anonymous_Returns401()
    {
        // Arrange
        await ResetStateAsync();
        await EnableFederationAsync();

        // Act
        var response = await Factory.CreateClient().PostAsJsonAsync("/api/federation/handshake/start", Body());

        // Assert
        response.StatusCode.ShouldBe(HttpStatusCode.Unauthorized);
    }

    [Fact(DisplayName = "When the caller is not an admin, POST handshake start returns Forbidden.")]
    public async Task Start_NonAdmin_Returns403()
    {
        // Arrange
        await ResetStateAsync();
        await EnableFederationAsync();
        using var client = await UserClient("start-user@test.com");

        // Act
        var response = await client.PostAsJsonAsync("/api/federation/handshake/start", Body());

        // Assert
        response.StatusCode.ShouldBe(HttpStatusCode.Forbidden);
    }

    [Fact(DisplayName = "When the caller has system settings and is not an admin, POST handshake start is authorized.")]
    public async Task Start_SettingsWithoutAdminRole_IsAuthorized()
    {
        // Arrange
        await ResetStateAsync();
        await EnableFederationAsync();
        using var client = await ClientWithSystemSettingsPermission("start-settings@test.com");

        // Act
        var response = await client.PostAsJsonAsync("/api/federation/handshake/start", Body());

        // Assert
        response.StatusCode.ShouldNotBe(HttpStatusCode.Unauthorized);
        response.StatusCode.ShouldNotBe(HttpStatusCode.Forbidden);
    }

    [Fact(DisplayName = "When federation is off, POST handshake start returns Forbidden.")]
    public async Task Start_FederationOff_Returns403()
    {
        // Arrange
        await ResetStateAsync();
        await EnableFederationAsync(enabled: false);
        using var client = await AdminClient("start-off@test.com");

        // Act
        var response = await client.PostAsJsonAsync("/api/federation/handshake/start", Body());

        // Assert
        response.StatusCode.ShouldBe(HttpStatusCode.Forbidden);
    }

    [Fact(DisplayName = "When the URL or invite code is invalid, POST handshake start returns Bad Request.")]
    public async Task Start_InvalidFields_Return400()
    {
        // Arrange
        await ResetStateAsync();
        await EnableFederationAsync();
        using var client = await AdminClient("start-bad@test.com");

        // Act
        var missingUrl = await client.PostAsJsonAsync("/api/federation/handshake/start", Body(url: " "));
        var missingInvite = await client.PostAsJsonAsync("/api/federation/handshake/start", Body(invite: " "));
        var httpUrl = await client.PostAsJsonAsync("/api/federation/handshake/start", Body(url: "http://remote.example.com"));

        // Assert
        missingUrl.StatusCode.ShouldBe(HttpStatusCode.BadRequest);
        missingInvite.StatusCode.ShouldBe(HttpStatusCode.BadRequest);
        httpUrl.StatusCode.ShouldBe(HttpStatusCode.BadRequest);
    }

    [Fact(DisplayName = "When the instance name is missing, POST handshake start returns Service Unavailable.")]
    public async Task Start_MissingName_Returns503()
    {
        // Arrange
        await ResetStateAsync();
        await EnableFederationAsync(instanceName: "");
        using var client = await AdminClient("start-identity@test.com");

        // Act
        var response = await client.PostAsJsonAsync("/api/federation/handshake/start", Body());

        // Assert
        response.StatusCode.ShouldBe(HttpStatusCode.ServiceUnavailable);
    }

    [Fact(DisplayName = "When the remote well-known document is rejected, POST handshake start returns Unprocessable Entity.")]
    public async Task Start_RemoteRejected_Returns422()
    {
        // Arrange
        await ResetStateAsync();
        await EnableFederationAsync();
        using var outbound = UseOutbound((_, _) => Task.FromResult(new HttpResponseMessage(HttpStatusCode.NotFound)));
        using var client = await AdminClient("start-reject@test.com");

        // Act
        var response = await client.PostAsJsonAsync("/api/federation/handshake/start", Body());

        // Assert
        response.StatusCode.ShouldBe(HttpStatusCode.UnprocessableEntity);
    }

    [Fact(DisplayName = "When the remote handshake completes, POST handshake start stores an active peer.")]
    public async Task Start_Success_StoresActivePeer()
    {
        // Arrange
        await ResetStateAsync();
        await EnableFederationAsync();
        var handshakeId = Guid.NewGuid();
        using var outbound = UseOutbound((request, _) =>
        {
            var path = request.RequestUri!.AbsolutePath;
            if (path.EndsWith("/.well-known/polybucket", StringComparison.Ordinal))
            {
                return Task.FromResult(Json(HttpStatusCode.OK, WellKnownJson()));
            }

            if (path.EndsWith("/federation/handshake/initiate", StringComparison.Ordinal))
            {
                return Task.FromResult(Json(HttpStatusCode.OK,
                    $"{{\"handshakeId\":\"{handshakeId}\",\"handshakeToken\":\"remote-handshake\",\"responderName\":\"Remote Node\",\"status\":\"Accepted\"}}"));
            }

            if (path.EndsWith("/federation/handshake/exchange-token", StringComparison.Ordinal))
            {
                return Task.FromResult(Json(HttpStatusCode.OK,
                    "{\"ourToken\":\"remote-federation-token\",\"status\":\"TokenExchanged\",\"tokenExpiry\":\"2026-12-01T00:00:00Z\"}"));
            }

            return Task.FromResult(new HttpResponseMessage(HttpStatusCode.NotFound));
        });
        using var client = await AdminClient("start-ok@test.com");

        // Act
        var response = await client.PostAsJsonAsync("/api/federation/handshake/start", Body());

        // Assert
        response.StatusCode.ShouldBe(HttpStatusCode.OK);
        var body = await ReadAsync<StartHandshakeResponse>(response);
        body.Status.ShouldBe(HandshakeStatus.TokenExchanged.ToString());
        body.RemoteUrl.ShouldBe("https://remote.example.com");
        DbContext.ChangeTracker.Clear();
        var peer = await DbContext.FederatedInstances.SingleAsync();
        peer.Status.ShouldBe(FederationStatus.Active);
        peer.BaseUrl.ShouldBe("https://remote.example.com");
        peer.OurToken.ShouldNotBeNullOrWhiteSpace();
        peer.TheirToken.ShouldNotBeNullOrWhiteSpace();

        var handshake = await DbContext.FederationHandshakes.SingleAsync();
        handshake.Status.ShouldBe(HandshakeStatus.TokenExchanged);
        handshake.ResponderInstanceId.ShouldBe(peer.Id);

        var historyResponse = await client.GetAsync("/api/federation/handshakes");
        historyResponse.StatusCode.ShouldBe(HttpStatusCode.OK);
        var history = await ReadAsync<List<FederationHandshakeHistoryItemDto>>(historyResponse);
        history.Count.ShouldBe(1);
        history[0].Status.ShouldBe(HandshakeStatus.TokenExchanged.ToString());
        history[0].PeerUrl.ShouldBe("https://remote.example.com");
        history[0].Direction.ShouldBe("Outbound");
    }

    private static object Body(
        string url = "https://remote.example.com",
        string invite = "remote-invite") => new
    {
        remoteUrl = url,
        remoteInviteCode = invite,
        remoteName = "Remote Node"
    };
}
