using System.Net;
using System.Net.Http.Json;
using System.Text.Json;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using PolyBucket.Api.Features.Authentication.Login.Domain;
using PolyBucket.Api.Features.Authentication.Services;
using PolyBucket.Api.Features.Users.BanUser.Domain;
using Shouldly;
using Xunit;

namespace PolyBucket.Api.Tests.Features.Authentication.SignIn;

[Collection("TestCollection")]
public class AuthSessionHardeningIntegrationTests : BaseIntegrationTest
{
    public AuthSessionHardeningIntegrationTests(TestCollectionFixture testFixture) : base(testFixture)
    {
    }

    [Fact(DisplayName = "When the user is banned, login returns invalid credentials.")]
    public async Task Login_BannedUser_ReturnsInvalidCredentials()
    {
        // Arrange
        await ResetStateAsync();
        var user = await CreateTestUser("banned-login@test.com");
        user.IsBanned = true;
        user.BannedAt = DateTime.UtcNow;
        await DbContext.SaveChangesAsync();
        var client = Factory.CreateClient();

        // Act
        var response = await client.PostAsJsonAsync("/api/auth/login", new LoginCommand
        {
            EmailOrUsername = user.Email,
            Password = "TestPassword123!"
        });

        // Assert
        response.StatusCode.ShouldBe(HttpStatusCode.Unauthorized);
        (await AuthHostSupport.ReadMessageAsync(response)).ShouldContain(AuthenticationAccountState.InvalidCredentialsMessage);
    }

    [Fact(DisplayName = "When CanLogin is false, login returns invalid credentials.")]
    public async Task Login_CanLoginFalse_ReturnsInvalidCredentials()
    {
        // Arrange
        await ResetStateAsync();
        var user = await CreateTestUser("cannot-login@test.com");
        user.CanLogin = false;
        await DbContext.SaveChangesAsync();
        var client = Factory.CreateClient();

        // Act
        var response = await client.PostAsJsonAsync("/api/auth/login", new LoginCommand
        {
            EmailOrUsername = user.Email,
            Password = "TestPassword123!"
        });

        // Assert
        response.StatusCode.ShouldBe(HttpStatusCode.Unauthorized);
        (await AuthHostSupport.ReadMessageAsync(response)).ShouldContain(AuthenticationAccountState.InvalidCredentialsMessage);
    }

    [Fact(DisplayName = "After a user is banned, refresh returns invalid credentials.")]
    public async Task Refresh_AfterBan_ReturnsUnauthorized()
    {
        // Arrange
        await ResetStateAsync();
        var user = await CreateTestUser("banned-refresh@test.com");
        var client = Factory.CreateClient();
        var login = await client.PostAsJsonAsync("/api/auth/login", new LoginCommand
        {
            EmailOrUsername = user.Email,
            Password = "TestPassword123!"
        });
        using var loginDoc = JsonDocument.Parse(await login.Content.ReadAsStringAsync());
        var refresh = loginDoc.RootElement.GetProperty("refreshToken").GetString()!;
        var banService = ServiceScope.ServiceProvider.GetRequiredService<IBanUserService>();
        var admin = await CreateTestUser("banned-refresh-admin@test.com");
        var adminRole = await AuthHostSupport.EnsureRoleAsync(DbContext, "Admin", 1000);
        await AuthHostSupport.AssignPrimaryRoleAsync(DbContext, admin.Id, adminRole);

        // Act
        await banService.BanUserAsync(user.Id, admin.Id, "test ban", null, CancellationToken.None);
        var refreshed = await client.PostAsJsonAsync("/api/auth/refresh-token", new { refreshToken = refresh });

        // Assert
        refreshed.StatusCode.ShouldBe(HttpStatusCode.Unauthorized);
    }

    [Fact(DisplayName = "When a user is banned, existing refresh tokens are revoked.")]
    public async Task Ban_RevokesRefreshTokens()
    {
        // Arrange
        await ResetStateAsync();
        var user = await CreateTestUser("ban-revoke@test.com");
        var client = Factory.CreateClient();
        await client.PostAsJsonAsync("/api/auth/login", new LoginCommand
        {
            EmailOrUsername = user.Email,
            Password = "TestPassword123!"
        });
        var banService = ServiceScope.ServiceProvider.GetRequiredService<IBanUserService>();
        var admin = await CreateTestUser("ban-revoke-admin@test.com");
        var adminRole = await AuthHostSupport.EnsureRoleAsync(DbContext, "Admin", 1000);
        await AuthHostSupport.AssignPrimaryRoleAsync(DbContext, admin.Id, adminRole);

        // Act
        await banService.BanUserAsync(user.Id, admin.Id, "test ban", null, CancellationToken.None);

        // Assert
        DbContext.ChangeTracker.Clear();
        (await DbContext.RefreshTokens.AsNoTracking().Where(rt => rt.UserId == user.Id).ToListAsync())
            .ShouldAllBe(token => token.RevokedAt != null);
    }

    [Fact(DisplayName = "After login, the refresh token row stores a hash, not the raw token.")]
    public async Task Login_PersistsHashedRefreshToken()
    {
        // Arrange
        await ResetStateAsync();
        var user = await CreateTestUser("hash-store@test.com");
        var client = Factory.CreateClient();

        // Act
        var login = await client.PostAsJsonAsync("/api/auth/login", new LoginCommand
        {
            EmailOrUsername = user.Email,
            Password = "TestPassword123!"
        });
        using var loginDoc = JsonDocument.Parse(await login.Content.ReadAsStringAsync());
        var refresh = loginDoc.RootElement.GetProperty("refreshToken").GetString()!;

        // Assert
        DbContext.ChangeTracker.Clear();
        var row = await DbContext.RefreshTokens.AsNoTracking().SingleAsync(rt => rt.UserId == user.Id);
        row.Token.ShouldBe(TokenHasher.Hash(refresh));
        row.Token.ShouldNotBe(refresh);
    }

    [Fact(DisplayName = "After the user changes email, refresh still works.")]
    public async Task Refresh_AfterEmailChange_Works()
    {
        // Arrange
        await ResetStateAsync();
        var user = await CreateTestUser("email-change-refresh@test.com");
        var client = Factory.CreateClient();
        var login = await client.PostAsJsonAsync("/api/auth/login", new LoginCommand
        {
            EmailOrUsername = user.Email,
            Password = "TestPassword123!"
        });
        using var loginDoc = JsonDocument.Parse(await login.Content.ReadAsStringAsync());
        var refresh = loginDoc.RootElement.GetProperty("refreshToken").GetString()!;
        user.Email = "new-email-change@test.com";
        await DbContext.SaveChangesAsync();

        // Act
        var refreshed = await client.PostAsJsonAsync("/api/auth/refresh-token", new { refreshToken = refresh });

        // Assert
        refreshed.StatusCode.ShouldBe(HttpStatusCode.OK);
    }

    [Fact(DisplayName = "When login fails, application logs do not contain the submitted identifier.")]
    public async Task Login_FailedAttempt_DoesNotLogIdentifier()
    {
        // Arrange
        await ResetStateAsync();
        var identifier = "secret-identifier-42@test.com";
        Factory.LogCapture.Clear();
        var client = Factory.CreateClient();

        // Act
        await client.PostAsJsonAsync("/api/auth/login", new LoginCommand
        {
            EmailOrUsername = identifier,
            Password = "WrongPassword123!"
        });

        // Assert
        Factory.LogCapture.CombinedText().ShouldNotContain(identifier);
    }
}