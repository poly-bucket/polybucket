using System.Net;
using System.Net.Http.Json;
using Microsoft.EntityFrameworkCore;
using PolyBucket.Database.Entities.Federation;
using PolyBucket.Api.Features.Federation.GetHandshakeHistory.Http;
using Shouldly;

namespace PolyBucket.Api.Tests.Features.Federation.InitiateHandshake;

[Collection("TestCollection")]
public class InitiateHandshakeIntegrationTests : FederationIntegrationTest
{
    public InitiateHandshakeIntegrationTests(TestCollectionFixture testFixture) : base(testFixture)
    {
    }

    [Fact(DisplayName = "When federation is off, POST /api/federation/handshake/initiate returns Forbidden.")]
    public async Task Initiate_FederationOff_Returns403()
    {
        // Arrange
        await ResetStateAsync();
        await EnableFederationAsync(enabled: false);
        using var client = Factory.CreateClient();

        // Act
        var response = await client.PostAsJsonAsync("/api/federation/handshake/initiate", Body());

        // Assert
        response.StatusCode.ShouldBe(HttpStatusCode.Forbidden);
    }

    [Fact(DisplayName = "When the instance name is missing, POST initiate returns Service Unavailable.")]
    public async Task Initiate_MissingName_Returns503()
    {
        // Arrange
        await ResetStateAsync();
        await EnableFederationAsync(instanceName: "");
        using var client = Factory.CreateClient();

        // Act
        var response = await client.PostAsJsonAsync("/api/federation/handshake/initiate", Body());

        // Assert
        response.StatusCode.ShouldBe(HttpStatusCode.ServiceUnavailable);
    }

    [Fact(DisplayName = "When a required field is missing, POST initiate returns Bad Request.")]
    public async Task Initiate_MissingFields_Return400()
    {
        // Arrange
        await ResetStateAsync();
        await EnableFederationAsync();
        using var client = Factory.CreateClient();

        // Act
        var missingUrl = await client.PostAsJsonAsync("/api/federation/handshake/initiate", Body(url: " "));
        var missingName = await client.PostAsJsonAsync("/api/federation/handshake/initiate", Body(name: " "));
        var missingCode = await client.PostAsJsonAsync("/api/federation/handshake/initiate", Body(invite: " "));

        // Assert
        missingUrl.StatusCode.ShouldBe(HttpStatusCode.BadRequest);
        missingName.StatusCode.ShouldBe(HttpStatusCode.BadRequest);
        missingCode.StatusCode.ShouldBe(HttpStatusCode.BadRequest);
    }

    [Fact(DisplayName = "When the initiator URL is not HTTPS, POST initiate returns Bad Request.")]
    public async Task Initiate_HttpUrl_Returns400()
    {
        // Arrange
        await ResetStateAsync();
        await EnableFederationAsync();
        using var client = Factory.CreateClient();

        // Act
        var response = await client.PostAsJsonAsync("/api/federation/handshake/initiate", Body(url: "http://remote.example.com"));

        // Assert
        response.StatusCode.ShouldBe(HttpStatusCode.BadRequest);
    }

    [Fact(DisplayName = "When the invite code is wrong, POST initiate returns Unprocessable Entity.")]
    public async Task Initiate_WrongInvite_Returns422()
    {
        // Arrange
        await ResetStateAsync();
        await EnableFederationAsync();
        using var client = Factory.CreateClient();

        // Act
        var response = await client.PostAsJsonAsync("/api/federation/handshake/initiate", Body(invite: "wrong-code"));

        // Assert
        response.StatusCode.ShouldBe(HttpStatusCode.UnprocessableEntity);
    }

    [Fact(DisplayName = "When the remote well-known document is valid, POST initiate stores a handshake.")]
    public async Task Initiate_Valid_StoresHandshake()
    {
        // Arrange
        await ResetStateAsync();
        await EnableFederationAsync();
        using var outbound = UseOutbound((request, _) =>
        {
            if (request.RequestUri!.AbsolutePath.EndsWith("/.well-known/polybucket", StringComparison.Ordinal))
            {
                return Task.FromResult(Json(HttpStatusCode.OK, WellKnownJson()));
            }

            return Task.FromResult(new HttpResponseMessage(HttpStatusCode.NotFound));
        });
        using var client = Factory.CreateClient();

        // Act
        var response = await client.PostAsJsonAsync("/api/federation/handshake/initiate", Body(url: "https://remote.example.com/"));

        // Assert
        response.StatusCode.ShouldBe(HttpStatusCode.OK);
        DbContext.ChangeTracker.Clear();
        var handshake = await DbContext.FederationHandshakes.SingleAsync();
        handshake.InitiatorUrl.ShouldBe("https://remote.example.com");
        handshake.HandshakeToken.ShouldNotBeNullOrWhiteSpace();
        handshake.Status.ShouldBe(HandshakeStatus.Accepted);

        var (adminClient, _) = await AdminClientWithUser("initiate-history-admin@test.com");
        var historyResponse = await adminClient.GetAsync("/api/federation/handshakes");
        historyResponse.StatusCode.ShouldBe(HttpStatusCode.OK);
        var history = await ReadAsync<List<FederationHandshakeHistoryItemDto>>(historyResponse);
        history.Count.ShouldBe(1);
        history[0].Status.ShouldBe(HandshakeStatus.Accepted.ToString());
        history[0].Direction.ShouldBe("Inbound");
        history[0].PeerUrl.ShouldBe("https://remote.example.com");
    }

    private static object Body(
        string url = "https://remote.example.com",
        string name = "Remote",
        string invite = InviteCode) => new
    {
        initiatorUrl = url,
        initiatorName = name,
        inviteCode = invite
    };
}
