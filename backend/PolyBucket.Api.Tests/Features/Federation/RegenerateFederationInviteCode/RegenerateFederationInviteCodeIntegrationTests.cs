using System.Net;
using System.Net.Http.Json;
using Microsoft.EntityFrameworkCore;
using PolyBucket.Api.Features.Federation.RegenerateFederationInviteCode.Http;
using Shouldly;

namespace PolyBucket.Api.Tests.Features.Federation.RegenerateFederationInviteCode;

[Collection("TestCollection")]
public class RegenerateFederationInviteCodeIntegrationTests : FederationIntegrationTest
{
    public RegenerateFederationInviteCodeIntegrationTests(TestCollectionFixture testFixture) : base(testFixture)
    {
    }

    [Fact(DisplayName = "When the caller is anonymous, POST regenerate invite code returns Unauthorized.")]
    public async Task Regenerate_Anonymous_Returns401()
    {
        // Arrange
        await ResetStateAsync();
        await EnableFederationAsync();

        // Act
        var response = await Factory.CreateClient().PostAsync("/api/federation/invite-code/regenerate", null);

        // Assert
        response.StatusCode.ShouldBe(HttpStatusCode.Unauthorized);
    }

    [Fact(DisplayName = "When the caller is not an admin, POST regenerate invite code returns Forbidden.")]
    public async Task Regenerate_NonAdmin_Returns403()
    {
        // Arrange
        await ResetStateAsync();
        await EnableFederationAsync();
        using var client = await UserClient("regen-user@test.com");

        // Act
        var response = await client.PostAsync("/api/federation/invite-code/regenerate", null);

        // Assert
        response.StatusCode.ShouldBe(HttpStatusCode.Forbidden);
    }

    [Fact(DisplayName = "When federation is off, POST regenerate invite code returns Forbidden.")]
    public async Task Regenerate_FederationOff_Returns403()
    {
        // Arrange
        await ResetStateAsync();
        await EnableFederationAsync(enabled: false);
        using var client = await AdminClient("regen-off@test.com");

        // Act
        var response = await client.PostAsync("/api/federation/invite-code/regenerate", null);

        // Assert
        response.StatusCode.ShouldBe(HttpStatusCode.Forbidden);
    }

    [Fact(DisplayName = "When an admin regenerates the invite code, each call returns a new code.")]
    public async Task Regenerate_Admin_ReplacesCode()
    {
        // Arrange
        await ResetStateAsync();
        await EnableFederationAsync(inviteCode: "old-code");
        using var client = await AdminClient("regen-admin@test.com");

        // Act
        var first = await client.PostAsync("/api/federation/invite-code/regenerate", null);
        var second = await client.PostAsync("/api/federation/invite-code/regenerate", null);

        // Assert
        first.StatusCode.ShouldBe(HttpStatusCode.OK);
        second.StatusCode.ShouldBe(HttpStatusCode.OK);
        var firstCode = (await ReadAsync<RegenerateFederationInviteCodeResponse>(first)).FederationInviteCode;
        var secondCode = (await ReadAsync<RegenerateFederationInviteCodeResponse>(second)).FederationInviteCode;
        firstCode.ShouldNotBe("old-code");
        secondCode.ShouldNotBe(firstCode);
        DbContext.ChangeTracker.Clear();
        (await DbContext.SystemSetups.SingleAsync()).FederationInviteCode.ShouldBe(secondCode);
    }
}
