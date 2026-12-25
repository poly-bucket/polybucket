using System.Net;
using System.Net.Http.Json;
using System.Text.Json;
using Microsoft.EntityFrameworkCore;
using PolyBucket.Api.Features.Authentication.GetActiveSessions.Domain;
using PolyBucket.Api.Features.Authentication.Login.Domain;
using PolyBucket.Api.Features.SystemSettings.Domain;
using RefreshToken = PolyBucket.Database.Entities.Authentication.RefreshToken;
using Shouldly;
using Xunit;

namespace PolyBucket.Api.Tests.Features.Authentication.Sessions;

[Collection("TestCollection")]
public class GetActiveSessionsIntegrationTests : BaseIntegrationTest
{
    public GetActiveSessionsIntegrationTests(TestCollectionFixture testFixture) : base(testFixture)
    {
    }

    [Fact(DisplayName = "When the caller is anonymous, the session list returns Unauthorized.")]
    public async Task GetActiveSessions_Anonymous_Returns401()
    {
        // Arrange
        await ResetStateAsync();
        var client = Factory.CreateClient();

        // Act
        var response = await client.GetAsync("/api/auth/account/sessions");

        // Assert
        response.StatusCode.ShouldBe(HttpStatusCode.Unauthorized);
    }

    [Fact(DisplayName = "When the user has no refresh tokens, the session list is empty.")]
    public async Task GetActiveSessions_Empty_Returns200()
    {
        // Arrange
        await ResetStateAsync();
        var user = await CreateTestUser("sessions-empty@test.com");
        var client = Factory.CreateClient();
        AuthHostSupport.SetBearer(client, TestJwtTokens.Create(user.Id.ToString()));

        // Act
        var response = await client.GetAsync("/api/auth/account/sessions");

        // Assert
        response.StatusCode.ShouldBe(HttpStatusCode.OK);
        var body = await response.Content.ReadFromJsonAsync<GetActiveSessionsResponse>();
        body.ShouldNotBeNull();
        body!.Sessions.ShouldBeEmpty();
    }

    [Fact(DisplayName = "When refresh tokens are disabled, the session list is empty.")]
    public async Task GetActiveSessions_RefreshDisabled_ReturnsEmpty()
    {
        // Arrange
        await ResetStateAsync();
        var user = await CreateTestUser("sessions-disabled@test.com");
        await AuthHostSupport.UpsertSettingAsync(DbContext, SystemSettingKeys.TokenEnableRefreshTokens, "false");
        DbContext.RefreshTokens.Add(new RefreshToken
        {
            Id = Guid.NewGuid(),
            Token = "still-there",
            UserId = user.Id,
            CreatedAt = DateTime.UtcNow,
            ExpiresAt = DateTime.UtcNow.AddDays(1),
            CreatedByIp = "10.0.0.8"
        });
        await DbContext.SaveChangesAsync();
        var client = Factory.CreateClient();
        AuthHostSupport.SetBearer(client, TestJwtTokens.Create(user.Id.ToString()));

        // Act
        var response = await client.GetAsync("/api/auth/account/sessions");

        // Assert
        response.StatusCode.ShouldBe(HttpStatusCode.OK);
        var body = await response.Content.ReadFromJsonAsync<GetActiveSessionsResponse>();
        body!.Sessions.ShouldBeEmpty();
    }

    [Fact(DisplayName = "When the caller is impersonating, the session list stays available.")]
    public async Task GetActiveSessions_WhileImpersonating_Returns200()
    {
        // Arrange
        await ResetStateAsync();
        var user = await CreateTestUser("sessions-impersonate@test.com");
        var client = Factory.CreateClient();
        AuthHostSupport.SetBearer(client, AuthHostSupport.ImpersonationToken(user.Id, Guid.NewGuid(), "User"));

        // Act
        var response = await client.GetAsync("/api/auth/account/sessions");

        // Assert
        response.StatusCode.ShouldBe(HttpStatusCode.OK);
    }
}

[Collection("TestCollection")]
public class RevokeAllSessionsIntegrationTests : BaseIntegrationTest
{
    public RevokeAllSessionsIntegrationTests(TestCollectionFixture testFixture) : base(testFixture)
    {
    }

    [Fact(DisplayName = "When every session is revoked, the previous refresh token returns Unauthorized.")]
    public async Task RevokeAll_ThenRefresh_Returns401()
    {
        // Arrange
        await ResetStateAsync();
        var user = await CreateTestUser("revoke-all@test.com");
        var client = Factory.CreateClient();
        var login = await client.PostAsJsonAsync("/api/auth/login", new LoginCommand
        {
            EmailOrUsername = user.Email,
            Password = "TestPassword123!"
        });
        login.StatusCode.ShouldBe(HttpStatusCode.OK);
        using var document = JsonDocument.Parse(await login.Content.ReadAsStringAsync());
        var access = document.RootElement.GetProperty("token").GetString()!;
        var refresh = document.RootElement.GetProperty("refreshToken").GetString()!;
        AuthHostSupport.SetBearer(client, access);

        // Act
        var revoke = await client.PostAsync("/api/auth/account/sessions/revoke-all", null);
        client.DefaultRequestHeaders.Authorization = null;
        var refreshed = await client.PostAsJsonAsync("/api/auth/refresh-token", new { refreshToken = refresh });

        // Assert
        revoke.StatusCode.ShouldBe(HttpStatusCode.OK);
        refreshed.StatusCode.ShouldBe(HttpStatusCode.Unauthorized);
    }

    [Fact(DisplayName = "When the caller is impersonating, revoke-all returns Forbidden.")]
    public async Task RevokeAll_WhileImpersonating_Returns403()
    {
        // Arrange
        await ResetStateAsync();
        var user = await CreateTestUser("revoke-all-impersonate@test.com");
        var client = Factory.CreateClient();
        AuthHostSupport.SetBearer(client, AuthHostSupport.ImpersonationToken(user.Id, Guid.NewGuid(), "User"));

        // Act
        var response = await client.PostAsync("/api/auth/account/sessions/revoke-all", null);

        // Assert
        await AuthHostSupport.AssertImpersonationBlockedAsync(response);
    }
}

[Collection("TestCollection")]
public class RevokeSessionIntegrationTests : BaseIntegrationTest
{
    public RevokeSessionIntegrationTests(TestCollectionFixture testFixture) : base(testFixture)
    {
    }

    [Fact(DisplayName = "When the session belongs to another user, revoke returns NotFound and that token still refreshes.")]
    public async Task RevokeSession_OtherUser_Returns404()
    {
        // Arrange
        await ResetStateAsync();
        var owner = await CreateTestUser("revoke-owner@test.com");
        var stranger = await CreateTestUser("revoke-stranger@test.com");
        var ownerClient = Factory.CreateClient();
        var ownerLogin = await ownerClient.PostAsJsonAsync("/api/auth/login", new LoginCommand
        {
            EmailOrUsername = owner.Email,
            Password = "TestPassword123!"
        });
        using var document = JsonDocument.Parse(await ownerLogin.Content.ReadAsStringAsync());
        var refresh = document.RootElement.GetProperty("refreshToken").GetString()!;
        DbContext.ChangeTracker.Clear();
        var refreshHash = PolyBucket.Api.Features.Authentication.Services.TokenHasher.Hash(refresh);
        var session = await DbContext.RefreshTokens.AsNoTracking().FirstAsync(item => item.Token == refreshHash);
        var strangerToken = await GetAuthToken(stranger.Email, "TestPassword123!");
        var client = Factory.CreateClient();
        AuthHostSupport.SetBearer(client, strangerToken);

        // Act
        var response = await client.PostAsync($"/api/auth/account/sessions/{session.Id}/revoke", null);
        client.DefaultRequestHeaders.Authorization = null;
        var refreshed = await client.PostAsJsonAsync("/api/auth/refresh-token", new { refreshToken = refresh });

        // Assert
        response.StatusCode.ShouldBe(HttpStatusCode.NotFound);
        refreshed.StatusCode.ShouldBe(HttpStatusCode.OK);
    }

    [Fact(DisplayName = "When the session id is not a guid, revoke returns BadRequest.")]
    public async Task RevokeSession_MalformedId_Returns400()
    {
        // Arrange
        await ResetStateAsync();
        var user = await CreateTestUser("revoke-bad-id@test.com");
        var token = await GetAuthToken(user.Email, "TestPassword123!");
        var client = Factory.CreateClient();
        AuthHostSupport.SetBearer(client, token);

        // Act
        var response = await client.PostAsync("/api/auth/account/sessions/not-a-guid/revoke", null);

        // Assert
        response.StatusCode.ShouldBe(HttpStatusCode.BadRequest);
    }

    [Fact(DisplayName = "When the caller is impersonating, revoke session returns Forbidden.")]
    public async Task RevokeSession_WhileImpersonating_Returns403()
    {
        // Arrange
        await ResetStateAsync();
        var user = await CreateTestUser("revoke-one-impersonate@test.com");
        var client = Factory.CreateClient();
        AuthHostSupport.SetBearer(client, AuthHostSupport.ImpersonationToken(user.Id, Guid.NewGuid(), "User"));

        // Act
        var response = await client.PostAsync($"/api/auth/account/sessions/{Guid.NewGuid()}/revoke", null);

        // Assert
        await AuthHostSupport.AssertImpersonationBlockedAsync(response);
    }
}
