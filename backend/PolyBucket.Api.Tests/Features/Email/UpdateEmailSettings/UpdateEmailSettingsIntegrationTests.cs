using System.Net;
using System.Net.Http.Json;
using System.Text.Json;
using PolyBucket.Api.Tests.Features.Email;
using Shouldly;

namespace PolyBucket.Api.Tests.Features.Email.UpdateEmailSettings;

[Collection("TestCollection")]
public class UpdateEmailSettingsIntegrationTests : EmailIntegrationTest
{
    private const string Secret = "smtp-secret-value";

    public UpdateEmailSettingsIntegrationTests(TestCollectionFixture testFixture) : base(testFixture)
    {
    }

    [Fact(DisplayName = "When the caller is anonymous, PUT /api/system-settings/email returns Unauthorized.")]
    public async Task UpdateEmailSettings_Anonymous_ReturnsUnauthorized()
    {
        // Arrange
        await ResetStateAsync();
        using var client = Factory.CreateClient();

        // Act
        var response = await client.PutAsJsonAsync(SettingsUrl, EmailSettingsBody());

        // Assert
        response.StatusCode.ShouldBe(HttpStatusCode.Unauthorized);
    }

    [Fact(DisplayName = "When the caller lacks system settings, PUT /api/system-settings/email returns Forbidden.")]
    public async Task UpdateEmailSettings_User_ReturnsForbidden()
    {
        // Arrange
        await ResetStateAsync();
        using var client = await ClientFor("update-mail-user@polybucket.test", "User");

        // Act
        var response = await client.PutAsJsonAsync(SettingsUrl, EmailSettingsBody());

        // Assert
        response.StatusCode.ShouldBe(HttpStatusCode.Forbidden);
        (await EmailSettingCountAsync()).ShouldBe(0);
    }

    [Fact(DisplayName = "When the extra role has system settings, PUT /api/system-settings/email returns Ok.")]
    public async Task UpdateEmailSettings_ExtraRole_ReturnsOk()
    {
        // Arrange
        await ResetStateAsync();
        using var client = await ClientWithSystemSettingsPermission("update-mail-extra@polybucket.test");

        // Act
        var response = await client.PutAsJsonAsync(SettingsUrl, EmailSettingsBody());

        // Assert
        response.StatusCode.ShouldBe(HttpStatusCode.OK);
    }

    [Fact(DisplayName = "When the body is missing or a field is outside its length or range, the update returns BadRequest and stores nothing.")]
    public async Task UpdateEmailSettings_InvalidModel_ReturnsBadRequest()
    {
        // Arrange
        await ResetStateAsync();
        var (client, _) = await AdminClient("update-mail-model@polybucket.test");
        using var _client = client;

        // Act
        var missing = await client.PutAsync(SettingsUrl, NullJson());
        var lowPort = await client.PutAsJsonAsync(SettingsUrl, EmailSettingsBody(smtpPort: 0));
        var highPort = await client.PutAsJsonAsync(SettingsUrl, EmailSettingsBody(smtpPort: 65536));
        var longHost = await client.PutAsJsonAsync(SettingsUrl, EmailSettingsBody(smtpHost: new string('h', 256)));
        var longFrom = await client.PutAsJsonAsync(SettingsUrl, EmailSettingsBody(fromAddress: new string('a', 321)));

        // Assert
        missing.StatusCode.ShouldBe(HttpStatusCode.BadRequest);
        lowPort.StatusCode.ShouldBe(HttpStatusCode.BadRequest);
        highPort.StatusCode.ShouldBe(HttpStatusCode.BadRequest);
        longHost.StatusCode.ShouldBe(HttpStatusCode.BadRequest);
        longFrom.StatusCode.ShouldBe(HttpStatusCode.BadRequest);
        (await EmailSettingCountAsync()).ShouldBe(0);
    }

    [Fact(DisplayName = "When SMTP settings fail domain checks, the update returns BadRequest with each error.")]
    public async Task UpdateEmailSettings_InvalidSmtp_ReturnsBadRequest()
    {
        // Arrange
        await ResetStateAsync();
        var (client, _) = await AdminClient("update-mail-smtp@polybucket.test");
        using var _client = client;

        // Act
        var response = await client.PutAsJsonAsync(SettingsUrl, EmailSettingsBody(
            transport: "Smtp",
            smtpHost: "",
            fromAddress: "nope",
            replyTo: "nope",
            publicBaseUrl: "models.example"));

        // Assert
        response.StatusCode.ShouldBe(HttpStatusCode.BadRequest);
        var json = await response.Content.ReadAsStringAsync();
        json.ShouldContain("SMTP host");
        json.ShouldContain("From address");
        json.ShouldContain("Reply-To");
        json.ShouldContain("absolute URL");
        (await EmailSettingCountAsync()).ShouldBe(0);
    }

    [Fact(DisplayName = "When verification is required while delivery is disabled, the update returns BadRequest.")]
    public async Task UpdateEmailSettings_RequireVerificationWhileDisabled_ReturnsBadRequest()
    {
        // Arrange
        await ResetStateAsync();
        var (client, _) = await AdminClient("update-mail-disabled@polybucket.test");
        using var _client = client;

        // Act
        var response = await client.PutAsJsonAsync(SettingsUrl, EmailSettingsBody(
            transport: "Disabled",
            requireEmailVerification: true));

        // Assert
        response.StatusCode.ShouldBe(HttpStatusCode.BadRequest);
        (await response.Content.ReadAsStringAsync()).ShouldContain("delivery is disabled");
        (await EmailSettingCountAsync()).ShouldBe(0);
    }

    [Fact(DisplayName = "When verification is required without a usable public URL, the update returns BadRequest.")]
    public async Task UpdateEmailSettings_RequireVerificationWithoutPublicUrl_ReturnsBadRequest()
    {
        // Arrange
        await ResetStateAsync();
        var (client, _) = await AdminClient("update-mail-url@polybucket.test");
        using var _client = client;
        await EnableLogEmailAsync();
        DbContext.SystemSettings.Add(new SystemSetting
        {
            Key = EmailSystemSettingKeys.EmailLastSuccessfulTestAt,
            Value = DateTime.UtcNow.AddHours(-1).ToString("O")
        });
        await DbContext.SaveChangesAsync();
        InvalidateEmail();

        // Act
        var response = await client.PutAsJsonAsync(SettingsUrl, EmailSettingsBody(
            publicBaseUrl: "models.example",
            requireEmailVerification: true));

        // Assert
        response.StatusCode.ShouldBe(HttpStatusCode.BadRequest);
        (await response.Content.ReadAsStringAsync()).ShouldContain("public base URL");
        (await EmailSettingAsync(EmailSystemSettingKeys.EmailRequireVerification)).ShouldBeNull();
    }

    [Fact(DisplayName = "When verification is required without a test in the last 24 hours, the update returns BadRequest.")]
    public async Task UpdateEmailSettings_RequireVerificationWithoutRecentTest_ReturnsBadRequest()
    {
        // Arrange
        await ResetStateAsync();
        var (client, _) = await AdminClient("update-mail-test@polybucket.test");
        using var _client = client;
        await EnableLogEmailAsync();

        // Act
        var response = await client.PutAsJsonAsync(SettingsUrl, EmailSettingsBody(requireEmailVerification: true));

        // Assert
        response.StatusCode.ShouldBe(HttpStatusCode.BadRequest);
        (await response.Content.ReadAsStringAsync()).ShouldContain("successful test email");
        (await EmailSettingAsync(EmailSystemSettingKeys.EmailRequireVerification)).ShouldBeNull();
    }

    [Fact(DisplayName = "When log settings include extra spaces, the stored host, name, and public URL are normalized and a blank password is not stored.")]
    public async Task UpdateEmailSettings_Whitespace_IsNormalized()
    {
        // Arrange
        await ResetStateAsync();
        var (client, _) = await AdminClient("update-mail-trim@polybucket.test");
        using var _client = client;

        // Act
        var response = await client.PutAsJsonAsync(SettingsUrl, EmailSettingsBody(
            smtpHost: "  mail.example.com  ",
            fromName: "   ",
            publicBaseUrl: "https://models.polybucket.test/"));

        // Assert
        response.StatusCode.ShouldBe(HttpStatusCode.OK);
        (await EmailSettingAsync(EmailSystemSettingKeys.EmailSmtpServer)).ShouldBe("mail.example.com");
        (await EmailSettingAsync(EmailSystemSettingKeys.EmailFromName)).ShouldBe("PolyBucket");
        (await EmailSettingAsync(EmailSystemSettingKeys.EmailPublicBaseUrl)).ShouldBe("https://models.polybucket.test");
        (await EmailSettingAsync(EmailSystemSettingKeys.EmailSmtpPassword)).ShouldBeNull();
    }

    [Fact(DisplayName = "When a new SMTP password is saved, it is encrypted, omitted from the body, and the last test timestamp is cleared.")]
    public async Task UpdateEmailSettings_NewPassword_IsEncryptedAndOmitted()
    {
        // Arrange
        await ResetStateAsync();
        var (client, _) = await AdminClient("update-mail-password@polybucket.test");
        using var _client = client;
        await EnableLogEmailAsync();
        DbContext.SystemSettings.Add(new SystemSetting
        {
            Key = EmailSystemSettingKeys.EmailLastSuccessfulTestAt,
            Value = DateTime.UtcNow.AddHours(-1).ToString("O")
        });
        await DbContext.SaveChangesAsync();
        InvalidateEmail();

        // Act
        var response = await client.PutAsJsonAsync(SettingsUrl, EmailSettingsBody(
            transport: "Smtp",
            smtpHost: "smtp.example.com",
            smtpPassword: Secret));

        // Assert
        response.StatusCode.ShouldBe(HttpStatusCode.OK);
        var json = await response.Content.ReadAsStringAsync();
        json.ShouldNotContain(Secret);
        json.ShouldNotContain("smtpPassword");
        using var doc = JsonDocument.Parse(json);
        doc.RootElement.GetProperty("hasPassword").GetBoolean().ShouldBeTrue();
        (await EmailSettingAsync(EmailSystemSettingKeys.EmailSmtpPassword)).ShouldStartWith(SmtpPasswordProtector.Prefix);
        (await EmailSettingAsync(EmailSystemSettingKeys.EmailLastSuccessfulTestAt)).ShouldBeEmpty();
    }

    [Fact(DisplayName = "When clearPassword is set, the stored password is erased and the next read has hasPassword false.")]
    public async Task UpdateEmailSettings_ClearPassword_ErasesPassword()
    {
        // Arrange
        await ResetStateAsync();
        var (client, _) = await AdminClient("update-mail-clear@polybucket.test");
        using var _client = client;
        var saved = await client.PutAsJsonAsync(SettingsUrl, EmailSettingsBody(
            transport: "Smtp",
            smtpHost: "smtp.example.com",
            smtpPassword: Secret));
        saved.StatusCode.ShouldBe(HttpStatusCode.OK);

        // Act
        var cleared = await client.PutAsJsonAsync(SettingsUrl, EmailSettingsBody(
            transport: "Smtp",
            smtpHost: "smtp.example.com",
            clearPassword: true));
        var read = await client.GetAsync(SettingsUrl);

        // Assert
        cleared.StatusCode.ShouldBe(HttpStatusCode.OK);
        (await EmailSettingAsync(EmailSystemSettingKeys.EmailSmtpPassword)).ShouldBeEmpty();
        read.StatusCode.ShouldBe(HttpStatusCode.OK);
        using var doc = JsonDocument.Parse(await read.Content.ReadAsStringAsync());
        doc.RootElement.GetProperty("hasPassword").GetBoolean().ShouldBeFalse();
    }

    [Fact(DisplayName = "When a successful test used the current connection, requiring verification returns Ok.")]
    public async Task UpdateEmailSettings_RecentTest_AllowsVerification()
    {
        // Arrange
        await ResetStateAsync();
        var (client, _) = await AdminClient("update-mail-verify@polybucket.test");
        using var _client = client;
        await EnableLogEmailAsync();
        var test = await client.PostAsJsonAsync(TestUrl, new { testEmailAddress = "verify@polybucket.test" });
        test.StatusCode.ShouldBe(HttpStatusCode.OK);

        // Act
        var response = await client.PutAsJsonAsync(SettingsUrl, EmailSettingsBody(requireEmailVerification: true));

        // Assert
        response.StatusCode.ShouldBe(HttpStatusCode.OK);
        (await EmailSettingAsync(EmailSystemSettingKeys.EmailRequireVerification)).ShouldBe("true");
    }

    [Fact(DisplayName = "When the host changes after a recent test, requiring verification returns BadRequest.")]
    public async Task UpdateEmailSettings_HostChangeAfterTest_ReturnsBadRequest()
    {
        // Arrange
        await ResetStateAsync();
        var (client, _) = await AdminClient("update-mail-host@polybucket.test");
        using var _client = client;
        await EnableLogEmailAsync();
        var test = await client.PostAsJsonAsync(TestUrl, new { testEmailAddress = "host@polybucket.test" });
        test.StatusCode.ShouldBe(HttpStatusCode.OK);

        // Act
        var response = await client.PutAsJsonAsync(SettingsUrl, EmailSettingsBody(
            smtpHost: "smtp.other.example",
            requireEmailVerification: true));

        // Assert
        response.StatusCode.ShouldBe(HttpStatusCode.BadRequest);
        (await response.Content.ReadAsStringAsync()).ShouldContain("successful test email");
        (await EmailSettingAsync(EmailSystemSettingKeys.EmailRequireVerification)).ShouldBeNull();
    }

    [Fact(DisplayName = "When verification is already on, an old test timestamp still allows the save.")]
    public async Task UpdateEmailSettings_VerificationAlreadyOn_ReturnsOk()
    {
        // Arrange
        await ResetStateAsync();
        var (client, _) = await AdminClient("update-mail-already@polybucket.test");
        using var _client = client;
        await EnableLogEmailAsync();
        DbContext.SystemSettings.AddRange(
            new SystemSetting { Key = EmailSystemSettingKeys.EmailRequireVerification, Value = "true" },
            new SystemSetting
            {
                Key = EmailSystemSettingKeys.EmailLastSuccessfulTestAt,
                Value = DateTime.UtcNow.AddDays(-3).ToString("O")
            });
        await DbContext.SaveChangesAsync();
        InvalidateEmail();

        // Act
        var response = await client.PutAsJsonAsync(SettingsUrl, EmailSettingsBody(requireEmailVerification: true));

        // Assert
        response.StatusCode.ShouldBe(HttpStatusCode.OK);
        (await EmailSettingAsync(EmailSystemSettingKeys.EmailRequireVerification)).ShouldBe("true");
    }

    [Fact(DisplayName = "When the email subsystem is disabled, SMTP values are stored and the following read stays disabled.")]
    public async Task UpdateEmailSettings_SubsystemDisabled_StoresAndReadsDisabled()
    {
        // Arrange
        await ResetStateAsync();
        var (client, _) = await AdminClient("update-mail-subsystem@polybucket.test");
        using var _client = client;
        await DisableEmailSubsystemAsync();

        // Act
        var saved = await client.PutAsJsonAsync(SettingsUrl, EmailSettingsBody(
            transport: "Smtp",
            smtpHost: "smtp.example.com"));
        var read = await client.GetAsync(SettingsUrl);

        // Assert
        saved.StatusCode.ShouldBe(HttpStatusCode.OK);
        using var savedDoc = JsonDocument.Parse(await saved.Content.ReadAsStringAsync());
        savedDoc.RootElement.GetProperty("transport").GetString().ShouldBe("Disabled");
        (await EmailSettingAsync(EmailSystemSettingKeys.EmailSmtpServer)).ShouldBe("smtp.example.com");
        (await EmailSettingAsync(EmailSystemSettingKeys.EmailTransport)).ShouldBe(nameof(EmailTransportKind.Smtp));
        read.StatusCode.ShouldBe(HttpStatusCode.OK);
        using var readDoc = JsonDocument.Parse(await read.Content.ReadAsStringAsync());
        readDoc.RootElement.GetProperty("transport").GetString().ShouldBe("Disabled");
    }
}
