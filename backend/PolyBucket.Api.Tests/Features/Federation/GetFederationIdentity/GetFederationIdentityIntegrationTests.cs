using System.Net;
using System.Net.Http.Json;
using PolyBucket.Api.Features.Federation.GetFederationIdentity.Http;
using PolyBucket.Api.Middleware;
using Shouldly;

namespace PolyBucket.Api.Tests.Features.Federation.GetFederationIdentity;

[Collection("TestCollection")]
public class GetFederationIdentityIntegrationTests : FederationIntegrationTest
{
    public GetFederationIdentityIntegrationTests(TestCollectionFixture testFixture) : base(testFixture)
    {
    }

    [Fact(DisplayName = "When federation is off, GET /api/federation/identity returns Forbidden.")]
    public async Task GetIdentity_FederationOff_Returns403()
    {
        // Arrange
        await ResetStateAsync();
        await EnableFederationAsync(enabled: false);
        using var client = Factory.CreateClient();

        // Act
        var response = await client.GetAsync("/api/federation/identity");

        // Assert
        response.StatusCode.ShouldBe(HttpStatusCode.Forbidden);
    }

    [Fact(DisplayName = "When the instance name is missing, GET /api/federation/identity returns Service Unavailable.")]
    public async Task GetIdentity_MissingName_Returns503()
    {
        // Arrange
        await ResetStateAsync();
        await EnableFederationAsync(instanceName: " ");

        // Act
        var response = await Factory.CreateClient().GetAsync("/api/federation/identity");

        // Assert
        response.StatusCode.ShouldBe(HttpStatusCode.ServiceUnavailable);
    }

    [Fact(DisplayName = "When the identity is ready, GET /api/federation/identity returns FederationEnabled true.")]
    public async Task GetIdentity_Ready_ReturnsEnabled()
    {
        // Arrange
        await ResetStateAsync();
        await EnableFederationAsync();
        using var client = Factory.CreateClient();

        // Act
        var response = await client.GetAsync("/api/federation/identity");

        // Assert
        response.StatusCode.ShouldBe(HttpStatusCode.OK);
        var body = await ReadAsync<FederationIdentityResponse>(response);
        body.FederationEnabled.ShouldBeTrue();
        body.InstanceName.ShouldBe("PolyBucket Test");
        body.Software.ShouldBe("PolyBucket");
    }

    [Fact(DisplayName = "When the site is private, anonymous GET /api/federation/identity still returns OK.")]
    public async Task GetIdentity_PrivateSite_AnonymousReturnsOk()
    {
        // Arrange
        await ResetStateAsync();
        await EnableFederationAsync(allowPublicBrowsing: false);
        using var client = Factory.CreateClient();

        // Act
        var response = await client.GetAsync("/api/federation/identity");

        // Assert
        response.StatusCode.ShouldBe(HttpStatusCode.OK);
        response.Headers.Contains(PrivateSiteAccessMiddleware.MarkerHeader).ShouldBeFalse();
        (await ReadAsync<FederationIdentityResponse>(response)).FederationEnabled.ShouldBeTrue();
    }
}
