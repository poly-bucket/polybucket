using System.Net;
using System.Net.Http.Json;
using PolyBucket.Database.Entities.Authentication;
using TwoFactorAuthEntity = PolyBucket.Database.Entities.Authentication.TwoFactorAuth;
using Shouldly;
using Xunit;

namespace PolyBucket.Api.Tests.Features.Authentication.TwoFactorAuth;

[Collection("TestCollection")]
public class TwoFactorAuthGuardIntegrationTests : BaseIntegrationTest
{
    public TwoFactorAuthGuardIntegrationTests(TestCollectionFixture testFixture) : base(testFixture)
    {
    }

    [Fact(DisplayName = "When the caller is impersonating, two-factor mutations return Forbidden and status stays available.")]
    public async Task Mutations_WhileImpersonating_Return403()
    {
        // Arrange
        await ResetStateAsync();
        var user = await CreateTestUser("2fa-guard@test.com");
        var client = Factory.CreateClient();
        AuthHostSupport.SetBearer(client, AuthHostSupport.ImpersonationToken(user.Id, Guid.NewGuid(), "User"));

        // Act
        var status = await client.GetAsync("/api/auth/2fa/status");
        var initialize = await client.PostAsJsonAsync("/api/auth/2fa/initialize", new { });
        var enable = await client.PostAsJsonAsync("/api/auth/2fa/enable", new { token = "123456" });
        var disable = await client.PostAsJsonAsync("/api/auth/2fa/disable", new { });
        var regenerate = await client.PostAsJsonAsync("/api/auth/2fa/regenerate-backup-codes", new { });

        // Assert
        status.StatusCode.ShouldBe(HttpStatusCode.OK);
        await AuthHostSupport.AssertImpersonationBlockedAsync(initialize);
        await AuthHostSupport.AssertImpersonationBlockedAsync(enable);
        await AuthHostSupport.AssertImpersonationBlockedAsync(disable);
        await AuthHostSupport.AssertImpersonationBlockedAsync(regenerate);
    }

    [Fact(DisplayName = "When two-factor status is read, the response omits the secret and the backup codes.")]
    public async Task Status_OmitsSecretAndCodes()
    {
        // Arrange
        await ResetStateAsync();
        var user = await CreateTestUser("2fa-status-secret@test.com");
        var record = new TwoFactorAuthEntity
        {
            Id = Guid.NewGuid(),
            UserId = user.Id,
            SecretKey = "TOP-SECRET-KEY",
            IsEnabled = true,
            CreatedAt = DateTime.UtcNow,
            CreatedById = user.Id,
            UpdatedById = user.Id,
            BackupCodes =
            [
                new BackupCode
                {
                    Id = Guid.NewGuid(),
                    Code = "BACKUP-CODE",
                    IsUsed = false,
                    CreatedAt = DateTime.UtcNow,
                    CreatedById = user.Id,
                    UpdatedById = user.Id
                }
            ]
        };
        DbContext.TwoFactorAuths.Add(record);
        await DbContext.SaveChangesAsync();
        var token = await GetAuthToken(user.Email, "TestPassword123!");
        var client = Factory.CreateClient();
        AuthHostSupport.SetBearer(client, token);

        // Act
        var response = await client.GetAsync("/api/auth/2fa/status");

        // Assert
        response.StatusCode.ShouldBe(HttpStatusCode.OK);
        var body = await response.Content.ReadAsStringAsync();
        body.ShouldNotContain("TOP-SECRET-KEY");
        body.ShouldNotContain("BACKUP-CODE");
        body.ShouldContain("remainingBackupCodes");
    }
}
