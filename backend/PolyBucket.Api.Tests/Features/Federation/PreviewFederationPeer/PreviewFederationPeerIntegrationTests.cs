using System.Net;
using System.Net.Http.Json;
using Microsoft.EntityFrameworkCore;
using PolyBucket.Api.Features.Federation.PreviewFederationPeer.Http;
using Shouldly;

namespace PolyBucket.Api.Tests.Features.Federation.PreviewFederationPeer;

[Collection("TestCollection")]
public class PreviewFederationPeerIntegrationTests : FederationIntegrationTest
{
    public PreviewFederationPeerIntegrationTests(TestCollectionFixture testFixture) : base(testFixture)
    {
    }

    [Fact(DisplayName = "When the caller is anonymous, POST handshake preview returns Unauthorized.")]
    public async Task Preview_Anonymous_Returns401()
    {
        // Arrange
        await ResetStateAsync();
        await EnableFederationAsync();

        // Act
        var response = await Factory.CreateClient().PostAsJsonAsync(
            "/api/federation/handshake/preview",
            Body());

        // Assert
        response.StatusCode.ShouldBe(HttpStatusCode.Unauthorized);
    }

    [Fact(DisplayName = "When the caller is not an admin, POST handshake preview returns Forbidden.")]
    public async Task Preview_NonAdmin_Returns403()
    {
        // Arrange
        await ResetStateAsync();
        await EnableFederationAsync();
        using var client = await UserClient("preview-user@test.com");

        // Act
        var response = await client.PostAsJsonAsync("/api/federation/handshake/preview", Body());

        // Assert
        response.StatusCode.ShouldBe(HttpStatusCode.Forbidden);
    }

    [Fact(DisplayName = "When federation is off, POST handshake preview returns Forbidden.")]
    public async Task Preview_FederationOff_Returns403()
    {
        // Arrange
        await ResetStateAsync();
        await EnableFederationAsync(enabled: false);
        using var client = await AdminClient("preview-off@test.com");

        // Act
        var response = await client.PostAsJsonAsync("/api/federation/handshake/preview", Body());

        // Assert
        response.StatusCode.ShouldBe(HttpStatusCode.Forbidden);
    }

    [Fact(DisplayName = "When the remote URL is invalid, POST handshake preview returns Bad Request.")]
    public async Task Preview_InvalidUrl_Returns400()
    {
        // Arrange
        await ResetStateAsync();
        await EnableFederationAsync();
        using var client = await AdminClient("preview-bad@test.com");

        // Act
        var missing = await client.PostAsJsonAsync("/api/federation/handshake/preview", Body(url: " "));
        var httpUrl = await client.PostAsJsonAsync(
            "/api/federation/handshake/preview",
            Body(url: "http://remote.example.com"));

        // Assert
        missing.StatusCode.ShouldBe(HttpStatusCode.BadRequest);
        httpUrl.StatusCode.ShouldBe(HttpStatusCode.BadRequest);
    }

    [Fact(DisplayName = "When the remote well-known document is valid, POST handshake preview returns identity.")]
    public async Task Preview_ValidWellKnown_Returns200()
    {
        // Arrange
        await ResetStateAsync();
        await EnableFederationAsync();
        using var outbound = UseOutbound((request, _) =>
        {
            if (request.RequestUri!.AbsolutePath.EndsWith("/.well-known/polybucket", StringComparison.Ordinal))
            {
                return Task.FromResult(Json(
                    HttpStatusCode.OK,
                    """{"software":"PolyBucket","instanceName":"Remote Node","federationEnabled":true}"""));
            }

            return Task.FromResult(new HttpResponseMessage(HttpStatusCode.NotFound));
        });
        using var client = await AdminClient("preview-ok@test.com");

        // Act
        var response = await client.PostAsJsonAsync("/api/federation/handshake/preview", Body());

        // Assert
        response.StatusCode.ShouldBe(HttpStatusCode.OK);
        var body = await ReadAsync<PreviewFederationPeerResponse>(response);
        body.RemoteUrl.ShouldBe("https://remote.example.com");
        body.InstanceName.ShouldBe("Remote Node");
        body.Software.ShouldBe("PolyBucket");
        body.FederationEnabled.ShouldBeTrue();
        DbContext.ChangeTracker.Clear();
        (await DbContext.FederationHandshakes.CountAsync()).ShouldBe(0);
        (await DbContext.FederatedInstances.CountAsync()).ShouldBe(0);
    }

    [Fact(DisplayName = "When the remote well-known document is rejected, POST handshake preview returns Unprocessable Entity.")]
    public async Task Preview_RemoteRejected_Returns422()
    {
        // Arrange
        await ResetStateAsync();
        await EnableFederationAsync();
        using var outbound = UseOutbound((_, _) => Task.FromResult(new HttpResponseMessage(HttpStatusCode.NotFound)));
        using var client = await AdminClient("preview-reject@test.com");

        // Act
        var response = await client.PostAsJsonAsync("/api/federation/handshake/preview", Body());

        // Assert
        response.StatusCode.ShouldBe(HttpStatusCode.UnprocessableEntity);
    }

    private static object Body(string url = "https://remote.example.com") => new { remoteUrl = url };
}