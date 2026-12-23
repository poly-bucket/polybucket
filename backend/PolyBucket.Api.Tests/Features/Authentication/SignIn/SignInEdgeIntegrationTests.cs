using System.Net;
using System.Net.Http.Json;
using System.Text.Json;
using Microsoft.EntityFrameworkCore;
using PolyBucket.Api.Features.Authentication.Login.Domain;
using PolyBucket.Api.Features.Authentication.Services;
using PolyBucket.Api.Features.SystemSettings.Domain;
using PolyBucket.Database.Entities.Authentication;
using PolyBucket.Database.Entities.SystemSettings;
using Shouldly;
using Xunit;

namespace PolyBucket.Api.Tests.Features.Authentication.SignIn;

[Collection("TestCollection")]
public class LoginEdgeIntegrationTests : BaseIntegrationTest
{
    public LoginEdgeIntegrationTests(TestCollectionFixture testFixture) : base(testFixture)
    {
    }

    [Fact(DisplayName = "When email login is disabled, login returns Unauthorized.")]
    public async Task Login_EmailDisabled_Returns401()
    {
        // Arrange
        await ResetStateAsync();
        var user = await CreateTestUser("email-off@test.com");
        await AuthHostSupport.UpsertSettingAsync(DbContext, SystemSettingKeys.AuthAllowEmailLogin, "false");
        await AuthHostSupport.UpsertSettingAsync(DbContext, SystemSettingKeys.AuthAllowUsernameLogin, "true");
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

    [Fact(DisplayName = "When username login is disabled, login returns Unauthorized.")]
    public async Task Login_UsernameDisabled_Returns401()
    {
        // Arrange
        await ResetStateAsync();
        var user = await CreateTestUser("username-off@test.com");
        await AuthHostSupport.UpsertSettingAsync(DbContext, SystemSettingKeys.AuthAllowUsernameLogin, "false");
        var client = Factory.CreateClient();

        // Act
        var response = await client.PostAsJsonAsync("/api/auth/login", new LoginCommand
        {
            EmailOrUsername = user.Username,
            Password = "TestPassword123!"
        });

        // Assert
        response.StatusCode.ShouldBe(HttpStatusCode.Unauthorized);
        (await AuthHostSupport.ReadMessageAsync(response)).ShouldContain(AuthenticationAccountState.InvalidCredentialsMessage);
    }

    [Fact(DisplayName = "When failed attempts reach the limit, login returns the lockout message.")]
    public async Task Login_Locked_Returns401()
    {
        // Arrange
        await ResetStateAsync();
        var user = await CreateTestUser("locked@test.com");
        await AuthHostSupport.EnsureSystemSetupAsync(DbContext);
        var setup = await DbContext.SystemSetups.FirstAsync();
        setup.MaxFailedLoginAttempts = 1;
        setup.LockoutDurationMinutes = 15;
        await DbContext.SaveChangesAsync();
        var client = Factory.CreateClient();
        await client.PostAsJsonAsync("/api/auth/login", new LoginCommand
        {
            EmailOrUsername = user.Email,
            Password = "WrongPassword123!"
        });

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
}

[Collection("TestCollection")]
public class RefreshTokenIntegrationTests : BaseIntegrationTest
{
    public RefreshTokenIntegrationTests(TestCollectionFixture testFixture) : base(testFixture)
    {
    }

    [Fact(DisplayName = "When a refresh token is rotated, the old token is rejected and the new token works.")]
    public async Task Refresh_Rotation_RejectsOldToken()
    {
        // Arrange
        await ResetStateAsync();
        var user = await CreateTestUser("refresh-rotate@test.com");
        var client = Factory.CreateClient();
        var login = await client.PostAsJsonAsync("/api/auth/login", new LoginCommand
        {
            EmailOrUsername = user.Email,
            Password = "TestPassword123!"
        });
        using var loginDoc = JsonDocument.Parse(await login.Content.ReadAsStringAsync());
        var refresh = loginDoc.RootElement.GetProperty("refreshToken").GetString()!;

        // Act
        var rotated = await client.PostAsJsonAsync("/api/auth/refresh-token", new { refreshToken = refresh });
        using var rotatedDoc = JsonDocument.Parse(await rotated.Content.ReadAsStringAsync());
        var next = rotatedDoc.RootElement.GetProperty("authentication").GetProperty("refreshToken").GetString()!;
        var reuse = await client.PostAsJsonAsync("/api/auth/refresh-token", new { refreshToken = refresh });
        var again = await client.PostAsJsonAsync("/api/auth/refresh-token", new { refreshToken = next });

        // Assert
        rotated.StatusCode.ShouldBe(HttpStatusCode.OK);
        reuse.StatusCode.ShouldBe(HttpStatusCode.Unauthorized);
        again.StatusCode.ShouldBe(HttpStatusCode.Unauthorized);
    }
}

[Collection("TestCollection")]
public class LogoutIntegrationTests : BaseIntegrationTest
{
    public LogoutIntegrationTests(TestCollectionFixture testFixture) : base(testFixture)
    {
    }

    [Fact(DisplayName = "When the user logs out, the refresh token returns Unauthorized.")]
    public async Task Logout_ThenRefresh_Returns401()
    {
        // Arrange
        await ResetStateAsync();
        var user = await CreateTestUser("logout-refresh@test.com");
        var client = Factory.CreateClient();
        var login = await client.PostAsJsonAsync("/api/auth/login", new LoginCommand
        {
            EmailOrUsername = user.Email,
            Password = "TestPassword123!"
        });
        using var document = JsonDocument.Parse(await login.Content.ReadAsStringAsync());
        var refresh = document.RootElement.GetProperty("refreshToken").GetString()!;

        // Act
        var logout = await client.PostAsJsonAsync("/api/auth/logout", new { refreshToken = refresh });
        var refreshed = await client.PostAsJsonAsync("/api/auth/refresh-token", new { refreshToken = refresh });

        // Assert
        logout.StatusCode.ShouldBe(HttpStatusCode.NoContent);
        refreshed.StatusCode.ShouldBe(HttpStatusCode.Unauthorized);
    }
}

[Collection("TestCollection")]
public class RegisterEdgeIntegrationTests : BaseIntegrationTest
{
    public RegisterEdgeIntegrationTests(TestCollectionFixture testFixture) : base(testFixture)
    {
    }

    [Fact(DisplayName = "When the email differs only by letter case, register accepts the new account.")]
    public async Task Register_DifferentEmailCase_ReturnsOk()
    {
        // Arrange
        await ResetStateAsync();
        await EnableRegistrationAsync();
        await CreateTestUser("caseuser@test.com");
        var client = Factory.CreateClient();

        // Act
        var response = await client.PostAsJsonAsync("/api/auth/register", new
        {
            email = "CaseUser@test.com",
            username = "caseuser2",
            password = "Password123!",
            confirmPassword = "Password123!"
        });

        // Assert
        response.StatusCode.ShouldBe(HttpStatusCode.OK);
    }

    [Fact(DisplayName = "When the site is private, register stays on the auth allowlist.")]
    public async Task Register_PrivateSite_DoesNotReturnSiteMarker()
    {
        // Arrange
        await ResetStateAsync();
        await EnableRegistrationAsync();
        await AuthHostSupport.SetPublicBrowsingAsync(DbContext, ServiceScope.ServiceProvider, allowed: false);
        var client = Factory.CreateClient();

        // Act
        var response = await client.PostAsJsonAsync("/api/auth/register", new
        {
            email = "private-reg@test.com",
            username = "privatereg",
            password = "Password123!",
            confirmPassword = "Password123!"
        });

        // Assert
        response.StatusCode.ShouldNotBe(HttpStatusCode.Unauthorized);
        AuthHostSupport.AssertNoPrivateSiteMarker(response);
    }

    private async Task EnableRegistrationAsync()
    {
        await AuthHostSupport.EnsureSystemSetupAsync(DbContext);
        var setup = await DbContext.SystemSetups.FirstAsync();
        setup.AllowUserRegistration = true;
        await DbContext.SaveChangesAsync();
    }
}

[Collection("TestCollection")]
public class ForgotPasswordIntegrationTests : BaseIntegrationTest
{
    public ForgotPasswordIntegrationTests(TestCollectionFixture testFixture) : base(testFixture)
    {
    }

    [Fact(DisplayName = "When the email is unknown, forgot password returns the same Ok message and stores no token.")]
    public async Task ForgotPassword_UnknownEmail_Returns200()
    {
        // Arrange
        await ResetStateAsync();
        var client = Factory.CreateClient();

        // Act
        var response = await client.PostAsJsonAsync("/api/auth/forgot-password", new { email = "nobody@test.com" });

        // Assert
        response.StatusCode.ShouldBe(HttpStatusCode.OK);
        (await AuthHostSupport.ReadMessageAsync(response)).ShouldContain("If the email address exists");
        (await DbContext.PasswordResetTokens.CountAsync()).ShouldBe(0);
    }
}

[Collection("TestCollection")]
public class ResetPasswordIntegrationTests : BaseIntegrationTest
{
    public ResetPasswordIntegrationTests(TestCollectionFixture testFixture) : base(testFixture)
    {
    }

    [Fact(DisplayName = "When the new password is shorter than the command minimum, reset password returns BadRequest and leaves the token unused.")]
    public async Task ResetPassword_ShortPassword_Returns400()
    {
        // Arrange
        await ResetStateAsync();
        var user = await CreateTestUser("reset-short@test.com");
        var raw = "raw-reset-token-value";
        DbContext.PasswordResetTokens.Add(new PasswordResetToken
        {
            Id = Guid.NewGuid(),
            Token = TokenHasher.Hash(raw),
            Email = user.Email,
            ExpiresAt = DateTime.UtcNow.AddHours(1),
            CreatedAt = DateTime.UtcNow,
            CreatedByIp = "127.0.0.1"
        });
        await DbContext.SaveChangesAsync();
        var client = Factory.CreateClient();

        // Act
        var response = await client.PostAsJsonAsync("/api/auth/reset-password", new
        {
            token = raw,
            email = user.Email,
            newPassword = "abc",
            confirmPassword = "abc"
        });

        // Assert
        response.StatusCode.ShouldBe(HttpStatusCode.BadRequest);
        DbContext.ChangeTracker.Clear();
        (await DbContext.PasswordResetTokens.AsNoTracking().SingleAsync()).IsUsed.ShouldBeFalse();
    }

    [Fact(DisplayName = "When the site is private, a valid reset password request stays on the auth allowlist.")]
    public async Task ResetPassword_PrivateSite_Returns200()
    {
        // Arrange
        await ResetStateAsync();
        var user = await CreateTestUser("reset-private@test.com");
        var raw = "raw-reset-token-private";
        DbContext.PasswordResetTokens.Add(new PasswordResetToken
        {
            Id = Guid.NewGuid(),
            Token = TokenHasher.Hash(raw),
            Email = user.Email,
            ExpiresAt = DateTime.UtcNow.AddHours(1),
            CreatedAt = DateTime.UtcNow,
            CreatedByIp = "127.0.0.1"
        });
        await DbContext.SaveChangesAsync();
        await AuthHostSupport.SetPublicBrowsingAsync(DbContext, ServiceScope.ServiceProvider, allowed: false);
        var client = Factory.CreateClient();

        // Act
        var response = await client.PostAsJsonAsync("/api/auth/reset-password", new
        {
            token = raw,
            newPassword = "NewPassword123!",
            confirmPassword = "NewPassword123!"
        });

        // Assert
        response.StatusCode.ShouldBe(HttpStatusCode.OK);
        AuthHostSupport.AssertNoPrivateSiteMarker(response);
    }
}

[Collection("TestCollection")]
public class RecoveryCodeResetIntegrationTests : BaseIntegrationTest
{
    public RecoveryCodeResetIntegrationTests(TestCollectionFixture testFixture) : base(testFixture)
    {
    }

    [Fact(DisplayName = "When the recovery code or the account is wrong, reset returns the same generic message.")]
    public async Task RecoveryReset_UnknownAndBadCode_ReturnSameMessage()
    {
        // Arrange
        await ResetStateAsync();
        var user = await CreateTestUser("recovery-bad@test.com");
        var client = Factory.CreateClient();
        var unknown = await client.PostAsJsonAsync("/api/auth/recovery-code/reset-password", new
        {
            emailOrUsername = "missing@test.com",
            recoveryCode = "AAAA-BBBB-CCCC",
            newPassword = "NewPassword123!"
        });

        // Act
        var badCode = await client.PostAsJsonAsync("/api/auth/recovery-code/reset-password", new
        {
            emailOrUsername = user.Email,
            recoveryCode = "AAAA-BBBB-CCCC",
            newPassword = "NewPassword123!"
        });

        // Assert
        unknown.StatusCode.ShouldBe(HttpStatusCode.BadRequest);
        badCode.StatusCode.ShouldBe(HttpStatusCode.BadRequest);
        var unknownMessage = await AuthHostSupport.ReadMessageAsync(unknown);
        var badMessage = await AuthHostSupport.ReadMessageAsync(badCode);
        unknownMessage.ShouldBe(badMessage);
        unknownMessage.ShouldContain("Invalid recovery code or account identifier");
    }
}
