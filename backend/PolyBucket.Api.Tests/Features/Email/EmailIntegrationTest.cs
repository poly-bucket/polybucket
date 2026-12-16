using System.Net.Http.Headers;
using System.Text.Json;
using System.Text.Json.Serialization;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using PolyBucket.Api.Features.ACL.Domain;
using PolyBucket.Api.Tests.Features.ACL;

namespace PolyBucket.Api.Tests.Features.Email;

public abstract class EmailIntegrationTest : BaseIntegrationTest
{
    protected const string Password = "TestPassword123!";
    protected const string SettingsUrl = "/api/system-settings/email";
    protected const string OutboxUrl = "/api/admin/email/outbox";
    protected const string TestUrl = "/api/system-settings/email/test";

    protected static readonly JsonSerializerOptions JsonOptions = new()
    {
        PropertyNameCaseInsensitive = true,
        Converters = { new JsonStringEnumConverter() }
    };

    protected EmailIntegrationTest(TestCollectionFixture testFixture) : base(testFixture)
    {
    }

    protected static string PreviewUrl(string key) => $"/api/admin/email/templates/{key}/preview";

    protected static string RetryUrl(Guid id) => $"/api/admin/email/outbox/{id}/retry";

    protected async Task<HttpClient> ClientFor(string email, string roleName)
    {
        var user = await CreateTestUser(email, Password);
        var role = await AclIntegrationUsers.RequireRole(DbContext, roleName);
        await AclIntegrationUsers.SetPrimaryRole(DbContext, user.Id, role.Id);
        return await AuthorizedClient(email);
    }

    protected async Task<(HttpClient Client, User User)> AdminClient(string email)
    {
        var user = await CreateTestUser(email, Password);
        var role = await AclIntegrationUsers.RequireRole(DbContext, "Admin");
        await AclIntegrationUsers.SetPrimaryRole(DbContext, user.Id, role.Id);
        return (await AuthorizedClient(email), user);
    }

    protected async Task<HttpClient> ClientWithSystemSettingsPermission(string email)
    {
        var user = await CreateTestUser(email, Password);
        var role = await AclIntegrationUsers.AddRole(DbContext, ($"Mail{Guid.NewGuid():N}")[..12], 40);
        await AclIntegrationUsers.Grant(DbContext, role.Id, PermissionConstants.ADMIN_SYSTEM_SETTINGS);
        await AclIntegrationUsers.SetPrimaryRole(DbContext, user.Id, role.Id);
        return await AuthorizedClient(email);
    }

    protected async Task EnableLogEmailAsync()
    {
        DbContext.SystemSettings.AddRange(
            new SystemSetting { Key = EmailSystemSettingKeys.EmailTransport, Value = nameof(EmailTransportKind.Log) },
            new SystemSetting { Key = EmailSystemSettingKeys.EmailFromAddress, Value = "noreply@polybucket.test" },
            new SystemSetting { Key = EmailSystemSettingKeys.EmailPublicBaseUrl, Value = "https://models.polybucket.test" });
        await DbContext.SaveChangesAsync();
        InvalidateEmail();
        Factory.EmailTransport.Clear();
    }

    protected async Task DisableEmailSubsystemAsync()
    {
        DbContext.SystemSetups.Add(new SystemSetup
        {
            Id = Guid.NewGuid(),
            DisableEmailSettings = true,
            CreatedAt = DateTime.UtcNow,
            UpdatedAt = DateTime.UtcNow
        });
        await DbContext.SaveChangesAsync();
        InvalidateEmail();
    }

    protected async Task<EmailMessage> SeedOutboxMessageAsync(
        EmailMessageStatus status,
        string recipient,
        DateTime? createdAt = null,
        int attempts = 1,
        DateTime? nextAttemptAt = null,
        DateTime? lockedUntil = null,
        string? lastError = null,
        string modelJson = "{}")
    {
        var message = new EmailMessage
        {
            Id = Guid.NewGuid(),
            TemplateKey = EmailTemplateKey.PasswordReset,
            Recipient = recipient,
            ModelJson = modelJson,
            Status = status,
            Attempts = attempts,
            NextAttemptAt = nextAttemptAt ?? DateTime.UtcNow,
            LockedUntil = lockedUntil,
            LastError = lastError,
            CreatedAt = createdAt ?? DateTime.UtcNow
        };
        DbContext.EmailMessages.Add(message);
        await DbContext.SaveChangesAsync();
        return message;
    }

    protected async Task<EmailMessage> ReloadMessageAsync(Guid id)
    {
        DbContext.ChangeTracker.Clear();
        return await DbContext.EmailMessages.AsNoTracking().SingleAsync(message => message.Id == id);
    }

    protected async Task<string?> EmailSettingAsync(string key)
    {
        DbContext.ChangeTracker.Clear();
        return await DbContext.SystemSettings.AsNoTracking()
            .Where(setting => setting.Key == key)
            .Select(setting => setting.Value)
            .FirstOrDefaultAsync();
    }

    protected async Task<int> EmailSettingCountAsync()
    {
        DbContext.ChangeTracker.Clear();
        return await DbContext.SystemSettings.AsNoTracking().CountAsync(setting => setting.Key.StartsWith("Email:"));
    }

    protected void InvalidateEmail() =>
        ServiceScope.ServiceProvider.GetRequiredService<IEmailSettingsResolver>().Invalidate();

    protected static StringContent NullJson() => new("null", System.Text.Encoding.UTF8, "application/json");

    protected static object EmailSettingsBody(
        string transport = "Log",
        string smtpHost = "",
        int smtpPort = 587,
        string smtpSecurity = "Auto",
        string smtpUsername = "",
        string? smtpPassword = null,
        bool clearPassword = false,
        string fromAddress = "noreply@polybucket.test",
        string fromName = "PolyBucket",
        string? replyTo = null,
        string publicBaseUrl = "https://models.polybucket.test",
        bool requireEmailVerification = false) => new
    {
        transport,
        smtpHost,
        smtpPort,
        smtpSecurity,
        smtpUsername,
        smtpPassword,
        clearPassword,
        allowInvalidCertificates = false,
        fromAddress,
        fromName,
        replyTo,
        publicBaseUrl,
        requireEmailVerification
    };

    private async Task<HttpClient> AuthorizedClient(string email)
    {
        var client = Factory.CreateClient();
        var token = await GetAuthTokenWithClient(client, email, Password);
        client.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue("Bearer", token);
        return client;
    }
}
