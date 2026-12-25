using System.Net;
using System.Net.Http.Json;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using PolyBucket.Api.Features.Authentication.Login.Domain;
using PolyBucket.Api.Features.Authentication.Services;
using PolyBucket.Api.Tests.Features.Authentication;
using PolyBucket.Database.Entities.Authentication;
using PolyBucket.Database.Persistence;
using Shouldly;
using Xunit;

namespace PolyBucket.Api.Tests.Features.Authentication.TwoFactorAuth;

[Collection("TestCollection")]
public class BackupCodeConcurrentLoginTests : BaseIntegrationTest
{
    private readonly PolyBucketDbContext _context;

    public BackupCodeConcurrentLoginTests(TestCollectionFixture testFixture) : base(testFixture)
    {
        _context = ServiceScope.ServiceProvider.GetRequiredService<PolyBucketDbContext>();
    }

    [Fact(DisplayName = "When two logins present the same unused backup code concurrently, only one succeeds.")]
    public async Task Login_ConcurrentBackupCode_OnlyOneSucceeds()
    {
        // Arrange
        var user = await UserFactory.CreateTestUser();
        var twoFactorAuth = new PolyBucket.Database.Entities.Authentication.TwoFactorAuth
        {
            Id = Guid.NewGuid(),
            UserId = user.Id,
            SecretKey = "JBSWY3DPEHPK3PXP",
            IsEnabled = true,
            EnabledAt = DateTime.UtcNow.AddDays(-1),
            CreatedAt = DateTime.UtcNow.AddDays(-1),
            CreatedById = user.Id,
            UpdatedAt = DateTime.UtcNow.AddDays(-1),
            UpdatedById = user.Id,
            Version = 1
        };
        await _context.TwoFactorAuths.AddAsync(twoFactorAuth);
        const string plaintextCode = "42424242";
        var backupCode = new BackupCode
        {
            Id = Guid.NewGuid(),
            TwoFactorAuthId = twoFactorAuth.Id,
            Code = plaintextCode,
            IsUsed = false,
            CreatedAt = DateTime.UtcNow,
            CreatedById = user.Id,
            UpdatedAt = DateTime.UtcNow,
            UpdatedById = user.Id,
            Version = 1
        };
        await _context.BackupCodes.AddAsync(backupCode);
        await _context.SaveChangesAsync();

        var loginCommand = new LoginCommand
        {
            EmailOrUsername = user.Email,
            Password = "TestPassword123!",
            BackupCode = plaintextCode
        };

        // Act
        var client1 = Factory.CreateClient();
        var client2 = Factory.CreateClient();
        var task1 = client1.PostAsJsonAsync("/api/auth/login", loginCommand);
        var task2 = client2.PostAsJsonAsync("/api/auth/login", loginCommand);
        await Task.WhenAll(task1, task2);
        var responses = new[] { task1.Result.StatusCode, task2.Result.StatusCode };
        var successCount = responses.Count(code => code == HttpStatusCode.OK);

        // Assert
        successCount.ShouldBe(1);
        responses.ShouldContain(HttpStatusCode.Unauthorized);

        _context.ChangeTracker.Clear();
        var stored = await _context.BackupCodes.SingleAsync(bc => bc.Id == backupCode.Id);
        stored.IsUsed.ShouldBeTrue();
    }

    [Fact(DisplayName = "When logging in with a hashed backup code at rest, the login succeeds once.")]
    public async Task Login_WithProtectedBackupCodeAtRest_Succeeds()
    {
        // Arrange
        var backupService = ServiceScope.ServiceProvider.GetRequiredService<ITwoFactorBackupCodeService>();
        var secretProtector = ServiceScope.ServiceProvider.GetRequiredService<ITwoFactorSecretProtector>();
        var user = await UserFactory.CreateTestUser();
        var twoFactorAuth = new PolyBucket.Database.Entities.Authentication.TwoFactorAuth
        {
            Id = Guid.NewGuid(),
            UserId = user.Id,
            SecretKey = secretProtector.ProtectSecret("JBSWY3DPEHPK3PXP"),
            IsEnabled = true,
            EnabledAt = DateTime.UtcNow.AddDays(-1),
            CreatedAt = DateTime.UtcNow.AddDays(-1),
            CreatedById = user.Id,
            UpdatedAt = DateTime.UtcNow.AddDays(-1),
            UpdatedById = user.Id,
            Version = 1
        };
        await _context.TwoFactorAuths.AddAsync(twoFactorAuth);
        const string plaintextCode = "13572468";
        var backupCode = new BackupCode
        {
            Id = Guid.NewGuid(),
            TwoFactorAuthId = twoFactorAuth.Id,
            Code = backupService.ProtectForStorage(plaintextCode),
            IsUsed = false,
            CreatedAt = DateTime.UtcNow,
            CreatedById = user.Id,
            UpdatedAt = DateTime.UtcNow,
            UpdatedById = user.Id,
            Version = 1
        };
        await _context.BackupCodes.AddAsync(backupCode);
        await _context.SaveChangesAsync();

        var loginCommand = new LoginCommand
        {
            EmailOrUsername = user.Email,
            Password = "TestPassword123!",
            BackupCode = plaintextCode
        };

        // Act
        var client = Factory.CreateClient();
        var response = await client.PostAsJsonAsync("/api/auth/login", loginCommand);

        // Assert
        response.StatusCode.ShouldBe(HttpStatusCode.OK);
        backupCode.Code.ShouldStartWith(TwoFactorBackupCodeProtector.Prefix);
    }
}