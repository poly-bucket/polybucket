using System.Net;
using System.Net.Http.Json;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using PolyBucket.Api.Features.Federation.RenewPeerToken.Http;
using PolyBucket.Api.Features.Federation.Services;
using PolyBucket.Database.Entities.Federation;
using Shouldly;

namespace PolyBucket.Api.Tests.Features.Federation.RenewPeerToken;

[Collection("TestCollection")]
public class RenewPeerTokenIntegrationTests : FederationIntegrationTest
{
    private const string RenewPath = "/api/federation/token/renew";

    public RenewPeerTokenIntegrationTests(TestCollectionFixture testFixture) : base(testFixture)
    {
    }

    [Fact(DisplayName = "When federation is off, POST token/renew returns Forbidden.")]
    public async Task Renew_FederationOff_Returns403()
    {
        // Arrange
        await ResetStateAsync();
        await EnableFederationAsync(enabled: false);
        using var client = Factory.CreateClient();

        // Act
        var response = await client.PostAsJsonAsync(RenewPath, new RenewPeerTokenRequest { Token = "new-token" });

        // Assert
        response.StatusCode.ShouldBe(HttpStatusCode.Forbidden);
    }

    [Fact(DisplayName = "When no peer token is sent, POST token/renew returns Unauthorized.")]
    public async Task Renew_NoBearer_Returns401()
    {
        // Arrange
        await ResetStateAsync();
        await EnableFederationAsync();
        var instance = await SeedInstanceAsync();
        var newToken = await CreatePeerTokenAsync(instance.Id);
        using var client = Factory.CreateClient();

        // Act
        var response = await client.PostAsJsonAsync(RenewPath, new RenewPeerTokenRequest { Token = newToken });

        // Assert
        response.StatusCode.ShouldBe(HttpStatusCode.Unauthorized);
    }

    [Fact(DisplayName = "When the caller peer is disabled, pending, or the audience does not match, POST token/renew returns Unauthorized.")]
    public async Task Renew_InvalidPeer_Returns401()
    {
        // Arrange
        await ResetStateAsync();
        await EnableFederationAsync();
        var disabled = await SeedInstanceAsync(name: "Disabled", isEnabled: false);
        var pending = await SeedInstanceAsync(name: "Pending", baseUrl: "https://pending.example.com", status: FederationStatus.Pending);
        var newToken = await CreatePeerTokenAsync(Guid.NewGuid());
        using var disabledClient = WithBearer(Factory.CreateClient(), await CreatePeerTokenAsync(disabled.Id));
        using var pendingClient = WithBearer(Factory.CreateClient(), await CreatePeerTokenAsync(pending.Id));
        using var wrongAudience = WithBearer(Factory.CreateClient(), await CreatePeerTokenAsync(Guid.NewGuid()));

        // Act
        var disabledResponse = await disabledClient.PostAsJsonAsync(RenewPath, new RenewPeerTokenRequest { Token = newToken });
        var pendingResponse = await pendingClient.PostAsJsonAsync(RenewPath, new RenewPeerTokenRequest { Token = newToken });
        var audienceResponse = await wrongAudience.PostAsJsonAsync(RenewPath, new RenewPeerTokenRequest { Token = newToken });

        // Assert
        disabledResponse.StatusCode.ShouldBe(HttpStatusCode.Unauthorized);
        pendingResponse.StatusCode.ShouldBe(HttpStatusCode.Unauthorized);
        audienceResponse.StatusCode.ShouldBe(HttpStatusCode.Unauthorized);
    }

    [Fact(DisplayName = "When the token is blank, POST token/renew returns Bad Request.")]
    public async Task Renew_BlankToken_Returns400()
    {
        // Arrange
        await ResetStateAsync();
        await EnableFederationAsync();
        var instance = await SeedInstanceAsync();
        using var client = WithBearer(Factory.CreateClient(), await CreatePeerTokenAsync(instance.Id));

        // Act
        var response = await client.PostAsJsonAsync(RenewPath, new RenewPeerTokenRequest { Token = " " });

        // Assert
        response.StatusCode.ShouldBe(HttpStatusCode.BadRequest);
    }

    [Fact(DisplayName = "When the new token is not a JWT, POST token/renew returns Bad Request and keeps the stored token.")]
    public async Task Renew_UnreadableToken_Returns400()
    {
        // Arrange
        await ResetStateAsync();
        await EnableFederationAsync();
        var storedToken = await EncryptTokenAsync("old-peer-token");
        var instance = await SeedInstanceAsync(theirToken: storedToken);
        using var client = WithBearer(Factory.CreateClient(), await CreatePeerTokenAsync(instance.Id));

        // Act
        var response = await client.PostAsJsonAsync(RenewPath, new RenewPeerTokenRequest { Token = "not-a-jwt" });

        // Assert
        response.StatusCode.ShouldBe(HttpStatusCode.BadRequest);
        DbContext.ChangeTracker.Clear();
        (await DbContext.FederatedInstances.SingleAsync(i => i.Id == instance.Id)).TheirToken.ShouldBe(storedToken);
    }

    [Fact(DisplayName = "When the caller is an active peer, POST token/renew stores the new encrypted token and expiry.")]
    public async Task Renew_ValidPeer_ReplacesTheirToken()
    {
        // Arrange
        await ResetStateAsync();
        await EnableFederationAsync();
        var instance = await SeedInstanceAsync(theirToken: await EncryptTokenAsync("old-peer-token"));
        var newToken = await CreatePeerTokenAsync(Guid.NewGuid());
        using var client = WithBearer(Factory.CreateClient(), await CreatePeerTokenAsync(instance.Id));

        // Act
        var response = await client.PostAsJsonAsync(RenewPath, new RenewPeerTokenRequest { Token = newToken });

        // Assert
        response.StatusCode.ShouldBe(HttpStatusCode.OK);
        var body = await ReadAsync<RenewPeerTokenResponse>(response);
        body.Status.ShouldBe("accepted");
        DbContext.ChangeTracker.Clear();
        var saved = await DbContext.FederatedInstances.SingleAsync(i => i.Id == instance.Id);
        saved.TheirTokenExpiry.ShouldNotBeNull();
        var tokens = ServiceScope.ServiceProvider.GetRequiredService<IFederationTokenService>();
        (await tokens.DecryptTokenAsync(saved.TheirToken!)).ShouldBe(newToken);
    }
}
