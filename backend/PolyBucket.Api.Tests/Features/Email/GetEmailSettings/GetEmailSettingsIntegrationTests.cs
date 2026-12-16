using System.Net;
using System.Net.Http.Json;
using System.Text.Json;
using PolyBucket.Api.Tests.Features.Email;
using Shouldly;

namespace PolyBucket.Api.Tests.Features.Email.GetEmailSettings;

[Collection("TestCollection")]
public class GetEmailSettingsIntegrationTests : EmailIntegrationTest
{
    public GetEmailSettingsIntegrationTests(TestCollectionFixture testFixture) : base(testFixture)
    {
    }

    [Fact(DisplayName = "When the caller is anonymous, GET /api/system-settings/email returns Unauthorized.")]
    public async Task GetEmailSettings_Anonymous_ReturnsUnauthorized()
    {
        // Arrange
        await ResetStateAsync();
        using var client = Factory.CreateClient();

        // Act
        var response = await client.GetAsync(SettingsUrl);

        // Assert
        response.StatusCode.ShouldBe(HttpStatusCode.Unauthorized);
    }

    [Fact(DisplayName = "When the caller lacks system settings, GET /api/system-settings/email returns Forbidden.")]
    public async Task GetEmailSettings_User_ReturnsForbidden()
    {
        // Arrange
        await ResetStateAsync();
        using var client = await ClientFor("settings-user@polybucket.test", "User");

        // Act
        var response = await client.GetAsync(SettingsUrl);

        // Assert
        response.StatusCode.ShouldBe(HttpStatusCode.Forbidden);
    }

    [Fact(DisplayName = "When the extra role has system settings, GET /api/system-settings/email returns Ok.")]
    public async Task GetEmailSettings_ExtraRole_ReturnsOk()
    {
        // Arrange
        await ResetStateAsync();
        using var client = await ClientWithSystemSettingsPermission("settings-extra@polybucket.test");

        // Act
        var response = await client.GetAsync(SettingsUrl);

        // Assert
        response.StatusCode.ShouldBe(HttpStatusCode.OK);
    }

    [Fact(DisplayName = "When email is not configured, the settings are disabled and the password is omitted.")]
    public async Task GetEmailSettings_Unconfigured_OmitsPassword()
    {
        // Arrange
        await ResetStateAsync();
        var (client, _) = await AdminClient("settings-empty@polybucket.test");
        using var _client = client;

        // Act
        var response = await client.GetAsync(SettingsUrl);

        // Assert
        response.StatusCode.ShouldBe(HttpStatusCode.OK);
        var json = await response.Content.ReadAsStringAsync();
        json.ShouldNotContain("smtpPassword");
        using var doc = JsonDocument.Parse(json);
        doc.RootElement.GetProperty("transport").GetString().ShouldBe("Disabled");
        doc.RootElement.GetProperty("hasPassword").GetBoolean().ShouldBeFalse();
    }

    [Fact(DisplayName = "When a password has been saved, hasPassword is true and the secret is absent.")]
    public async Task GetEmailSettings_SavedPassword_OmitsSecret()
    {
        // Arrange
        await ResetStateAsync();
        var (client, _) = await AdminClient("settings-password@polybucket.test");
        using var _client = client;
        const string secret = "smtp-secret-value";
        var saved = await client.PutAsJsonAsync(SettingsUrl, EmailSettingsBody(
            transport: "Smtp",
            smtpHost: "smtp.example.com",
            smtpPassword: secret));
        saved.StatusCode.ShouldBe(HttpStatusCode.OK);

        // Act
        var response = await client.GetAsync(SettingsUrl);

        // Assert
        response.StatusCode.ShouldBe(HttpStatusCode.OK);
        var json = await response.Content.ReadAsStringAsync();
        json.ShouldNotContain(secret);
        json.ShouldNotContain("smtpPassword");
        using var doc = JsonDocument.Parse(json);
        doc.RootElement.GetProperty("hasPassword").GetBoolean().ShouldBeTrue();
    }

    [Fact(DisplayName = "When SMTP is selected without a host, the settings return Ok and include the host validation error.")]
    public async Task GetEmailSettings_BlankSmtpHost_ReturnsValidationError()
    {
        // Arrange
        await ResetStateAsync();
        var (client, _) = await AdminClient("settings-host@polybucket.test");
        using var _client = client;
        DbContext.SystemSettings.AddRange(
            new SystemSetting { Key = EmailSystemSettingKeys.EmailTransport, Value = nameof(EmailTransportKind.Smtp) },
            new SystemSetting { Key = EmailSystemSettingKeys.EmailFromAddress, Value = "noreply@polybucket.test" },
            new SystemSetting { Key = EmailSystemSettingKeys.EmailSmtpServer, Value = "" });
        await DbContext.SaveChangesAsync();
        InvalidateEmail();

        // Act
        var response = await client.GetAsync(SettingsUrl);

        // Assert
        response.StatusCode.ShouldBe(HttpStatusCode.OK);
        var json = await response.Content.ReadAsStringAsync();
        json.ShouldContain("SMTP host");
    }

    [Fact(DisplayName = "When the email subsystem is disabled, SMTP rows still return a disabled transport.")]
    public async Task GetEmailSettings_SubsystemDisabled_ReturnsDisabled()
    {
        // Arrange
        await ResetStateAsync();
        var (client, _) = await AdminClient("settings-disabled@polybucket.test");
        using var _client = client;
        DbContext.SystemSettings.AddRange(
            new SystemSetting { Key = EmailSystemSettingKeys.EmailTransport, Value = nameof(EmailTransportKind.Smtp) },
            new SystemSetting { Key = EmailSystemSettingKeys.EmailSmtpServer, Value = "smtp.example.com" },
            new SystemSetting { Key = EmailSystemSettingKeys.EmailFromAddress, Value = "noreply@polybucket.test" });
        await DisableEmailSubsystemAsync();

        // Act
        var response = await client.GetAsync(SettingsUrl);

        // Assert
        response.StatusCode.ShouldBe(HttpStatusCode.OK);
        using var doc = JsonDocument.Parse(await response.Content.ReadAsStringAsync());
        doc.RootElement.GetProperty("transport").GetString().ShouldBe("Disabled");
    }
}
