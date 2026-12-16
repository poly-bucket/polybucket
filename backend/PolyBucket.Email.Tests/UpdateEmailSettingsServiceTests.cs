using System;
using System.Collections.Generic;
using System.Threading;
using System.Threading.Tasks;
using Microsoft.AspNetCore.DataProtection;
using Microsoft.Extensions.Logging.Abstractions;
using Moq;
using PolyBucket.Email;
using PolyBucket.Database.Entities.SystemSettings;
using PolyBucket.Email.Domain;
using Shouldly;
using Xunit;
using Fields = PolyBucket.Email.EffectiveEmailSettings.Fields;

namespace PolyBucket.Email.Tests;

public class UpdateEmailSettingsServiceTests
{
    private readonly Mock<IUpdateEmailSettingsRepository> _repository = new();
    private readonly Mock<IEmailSettingsResolver> _resolver = new();
    private readonly Mock<IEmailDispatchSignal> _dispatchSignal = new();
    private readonly SmtpPasswordProtector _protector = new(new EphemeralDataProtectionProvider());
    private IReadOnlyDictionary<string, string>? _saved;

    public UpdateEmailSettingsServiceTests()
    {
        _repository.Setup(r => r.UpsertAsync(It.IsAny<IReadOnlyDictionary<string, string>>(), It.IsAny<CancellationToken>()))
            .Callback<IReadOnlyDictionary<string, string>, CancellationToken>((values, _) => _saved = values)
            .Returns(Task.CompletedTask);
    }

    private UpdateEmailSettingsService CreateService(EffectiveEmailSettings current)
    {
        _resolver.Setup(r => r.GetEffectiveSettingsAsync(It.IsAny<CancellationToken>())).ReturnsAsync(current);
        return new UpdateEmailSettingsService(_repository.Object, _resolver.Object, _dispatchSignal.Object, _protector, TimeProvider.System, NullLogger<UpdateEmailSettingsService>.Instance);
    }

    private static EmailSettingsUpdate SmtpUpdate(string? password = null, bool clearPassword = false, bool requireVerification = false, string host = "smtp.example.com") =>
        new(EmailTransportKind.Smtp, host, 587, EmailSecurityMode.StartTls, "user", password, clearPassword, false,
            "noreply@example.com", "PolyBucket", null, "https://models.example.com", requireVerification);

    private static EffectiveEmailSettings CurrentSmtp(DateTime? lastTest = null, Dictionary<string, EmailSettingSource>? sources = null) => new()
    {
        Transport = EmailTransportKind.Smtp,
        SmtpHost = "smtp.example.com",
        SmtpPort = 587,
        SmtpSecurity = EmailSecurityMode.StartTls,
        SmtpUsername = "user",
        SmtpPassword = "existing",
        FromAddress = "noreply@example.com",
        FromName = "PolyBucket",
        PublicBaseUrl = "https://models.example.com",
        LastSuccessfulTestAt = lastTest,
        Sources = sources ?? new Dictionary<string, EmailSettingSource>()
    };

    [Fact(DisplayName = "When a new password is provided, it is stored encrypted and the connection test timestamp is cleared.")]
    public async Task Update_NewPassword_IsEncrypted()
    {
        // Arrange
        var service = CreateService(CurrentSmtp(DateTime.UtcNow));

        // Act
        await service.UpdateAsync(SmtpUpdate(password: "new-secret"));

        // Assert
        _saved![EmailSystemSettingKeys.EmailSmtpPassword].ShouldStartWith(SmtpPasswordProtector.Prefix);
        _saved[EmailSystemSettingKeys.EmailSmtpPassword].ShouldNotContain("new-secret");
        _saved[EmailSystemSettingKeys.EmailLastSuccessfulTestAt].ShouldBeEmpty();
        _resolver.Verify(r => r.Invalidate(), Times.Once);
    }

    [Fact(DisplayName = "When the password field is left blank, the stored password is not touched.")]
    public async Task Update_BlankPassword_KeepsExisting()
    {
        // Arrange
        var service = CreateService(CurrentSmtp());

        // Act
        await service.UpdateAsync(SmtpUpdate(password: null));

        // Assert
        _saved!.ContainsKey(EmailSystemSettingKeys.EmailSmtpPassword).ShouldBeFalse();
    }

    [Fact(DisplayName = "When clearPassword is set, the stored password is erased.")]
    public async Task Update_ClearPassword_ErasesPassword()
    {
        // Arrange
        var service = CreateService(CurrentSmtp());

        // Act
        await service.UpdateAsync(SmtpUpdate(clearPassword: true));

        // Assert
        _saved![EmailSystemSettingKeys.EmailSmtpPassword].ShouldBeEmpty();
    }

    [Fact(DisplayName = "When a field managed by environment variables is changed, the update is rejected with a conflict.")]
    public async Task Update_ChangingEnvironmentManagedField_ThrowsConflict()
    {
        // Arrange
        var service = CreateService(CurrentSmtp(sources: new Dictionary<string, EmailSettingSource> { [Fields.SmtpHost] = EmailSettingSource.Environment }));

        // Act
        var exception = await Should.ThrowAsync<ConflictException>(() => service.UpdateAsync(SmtpUpdate(host: "smtp.other.example")));

        // Assert
        exception.Message.ShouldContain(Fields.SmtpHost);
        _repository.Verify(r => r.UpsertAsync(It.IsAny<IReadOnlyDictionary<string, string>>(), It.IsAny<CancellationToken>()), Times.Never);
    }

    [Fact(DisplayName = "When environment-managed fields are sent back unchanged, they are accepted but not written to the database.")]
    public async Task Update_UnchangedEnvironmentField_IsSkipped()
    {
        // Arrange
        var service = CreateService(CurrentSmtp(sources: new Dictionary<string, EmailSettingSource> { [Fields.SmtpHost] = EmailSettingSource.Environment }));

        // Act
        await service.UpdateAsync(SmtpUpdate());

        // Assert
        _saved!.ContainsKey(EmailSystemSettingKeys.EmailSmtpServer).ShouldBeFalse();
        _saved.ContainsKey(EmailSystemSettingKeys.EmailFromAddress).ShouldBeTrue();
    }

    [Fact(DisplayName = "When email verification is turned on without a recent successful test, the update is rejected.")]
    public async Task Update_RequireVerificationWithoutRecentTest_ThrowsValidation()
    {
        // Arrange
        var service = CreateService(CurrentSmtp(lastTest: DateTime.UtcNow.AddDays(-3)));

        // Act
        var exception = await Should.ThrowAsync<DomainValidationException>(() => service.UpdateAsync(SmtpUpdate(requireVerification: true)));

        // Assert
        exception.Errors.ShouldContain(e => e.Contains("successful test email"));
    }

    [Fact(DisplayName = "When email verification is turned on after a test in the last 24 hours, the update succeeds.")]
    public async Task Update_RequireVerificationWithRecentTest_Succeeds()
    {
        // Arrange
        var service = CreateService(CurrentSmtp(lastTest: DateTime.UtcNow.AddHours(-1)));

        // Act
        await service.UpdateAsync(SmtpUpdate(requireVerification: true));

        // Assert
        _saved![EmailSystemSettingKeys.EmailRequireVerification].ShouldBe("true");
    }

    [Fact(DisplayName = "When SMTP is chosen without a host or valid From address, the update is rejected with validation errors.")]
    public async Task Update_InvalidSmtp_ThrowsValidation()
    {
        // Arrange
        var service = CreateService(new EffectiveEmailSettings());
        var update = SmtpUpdate(host: string.Empty) with { FromAddress = "nope" };

        // Act
        var exception = await Should.ThrowAsync<DomainValidationException>(() => service.UpdateAsync(update));

        // Assert
        exception.Errors.ShouldContain(e => e.Contains("SMTP host"));
        exception.Errors.ShouldContain(e => e.Contains("From address"));
    }

    [Fact(DisplayName = "When email verification is required while delivery is disabled, the update is rejected.")]
    public async Task Update_RequireVerificationWhileDisabled_ThrowsValidation()
    {
        // Arrange
        var service = CreateService(new EffectiveEmailSettings());
        var update = SmtpUpdate(requireVerification: true) with { Transport = EmailTransportKind.Disabled };

        // Act
        var exception = await Should.ThrowAsync<DomainValidationException>(() => service.UpdateAsync(update));

        // Assert
        exception.Errors.ShouldContain(e => e.Contains("delivery is disabled"));
        _dispatchSignal.Verify(s => s.Notify(), Times.Never);
    }

    [Fact(DisplayName = "When email verification is required without a public URL, the update is rejected.")]
    public async Task Update_RequireVerificationWithoutPublicUrl_ThrowsValidation()
    {
        // Arrange
        var service = CreateService(CurrentSmtp(DateTime.UtcNow) with { PublicBaseUrl = string.Empty });
        var update = SmtpUpdate(requireVerification: true) with { PublicBaseUrl = string.Empty };

        // Act
        var exception = await Should.ThrowAsync<DomainValidationException>(() => service.UpdateAsync(update));

        // Assert
        exception.Errors.ShouldContain(e => e.Contains("public base URL"));
    }

    [Fact(DisplayName = "When a recent test is followed by a host change, requiring verification is rejected and nothing is saved.")]
    public async Task Update_RequireVerificationAfterHostChange_ThrowsWithoutSave()
    {
        // Arrange
        var service = CreateService(CurrentSmtp(DateTime.UtcNow));

        // Act
        var exception = await Should.ThrowAsync<DomainValidationException>(() =>
            service.UpdateAsync(SmtpUpdate(host: "smtp.other.example", requireVerification: true)));

        // Assert
        exception.Errors.ShouldContain(e => e.Contains("successful test email"));
        _repository.Verify(r => r.UpsertAsync(It.IsAny<IReadOnlyDictionary<string, string>>(), It.IsAny<CancellationToken>()), Times.Never);
        _dispatchSignal.Verify(s => s.Notify(), Times.Never);
    }

    [Fact(DisplayName = "When the host changes and verification stays off, the connection test timestamp is cleared.")]
    public async Task Update_HostChangeWithoutVerification_ClearsLastTest()
    {
        // Arrange
        var service = CreateService(CurrentSmtp(DateTime.UtcNow));

        // Act
        await service.UpdateAsync(SmtpUpdate(host: "smtp.other.example"));

        // Assert
        _saved![EmailSystemSettingKeys.EmailLastSuccessfulTestAt].ShouldBeEmpty();
        _dispatchSignal.Verify(s => s.Notify(), Times.Once);
    }

    [Fact(DisplayName = "When verification is already on, an old test timestamp still allows the save.")]
    public async Task Update_VerificationAlreadyOn_DoesNotNeedNewTest()
    {
        // Arrange
        var current = CurrentSmtp(DateTime.UtcNow.AddDays(-3)) with { RequireEmailVerification = true };
        var service = CreateService(current);

        // Act
        await service.UpdateAsync(SmtpUpdate(requireVerification: true));

        // Assert
        _saved![EmailSystemSettingKeys.EmailRequireVerification].ShouldBe("true");
        _dispatchSignal.Verify(s => s.Notify(), Times.Once);
    }

    [Fact(DisplayName = "When text fields have extra spaces, the host is trimmed, a blank name becomes PolyBucket, the public URL loses its slash, and a blank reply-to is stored empty.")]
    public async Task Update_NormalizesWhitespace()
    {
        // Arrange
        var service = CreateService(CurrentSmtp());
        var update = SmtpUpdate() with
        {
            SmtpHost = "  smtp.example.com  ",
            FromName = "   ",
            ReplyTo = "   ",
            PublicBaseUrl = "https://models.example.com/"
        };

        // Act
        await service.UpdateAsync(update);

        // Assert
        _saved![EmailSystemSettingKeys.EmailSmtpServer].ShouldBe("smtp.example.com");
        _saved[EmailSystemSettingKeys.EmailFromName].ShouldBe("PolyBucket");
        _saved[EmailSystemSettingKeys.EmailPublicBaseUrl].ShouldBe("https://models.example.com");
        _saved[EmailSystemSettingKeys.EmailReplyTo].ShouldBeEmpty();
        _saved.ContainsKey(EmailSystemSettingKeys.EmailLastSuccessfulTestAt).ShouldBeFalse();
    }

    [Fact(DisplayName = "When reply-to is not an email or the public URL is not absolute, the update is rejected.")]
    public async Task Update_InvalidReplyToAndPublicUrl_ThrowsValidation()
    {
        // Arrange
        var service = CreateService(CurrentSmtp());
        var update = SmtpUpdate() with { ReplyTo = "not-an-email", PublicBaseUrl = "models.example" };

        // Act
        var exception = await Should.ThrowAsync<DomainValidationException>(() => service.UpdateAsync(update));

        // Assert
        exception.Errors.ShouldContain(e => e.Contains("Reply-To"));
        exception.Errors.ShouldContain(e => e.Contains("absolute URL"));
    }

    [Fact(DisplayName = "When clearPassword is set together with a new password, the stored password is erased.")]
    public async Task Update_ClearPasswordWinsOverNewPassword()
    {
        // Arrange
        var service = CreateService(CurrentSmtp());

        // Act
        await service.UpdateAsync(SmtpUpdate(password: "new-secret", clearPassword: true));

        // Assert
        _saved![EmailSystemSettingKeys.EmailSmtpPassword].ShouldBeEmpty();
    }

    [Fact(DisplayName = "When the host differs only by letter case, the connection test timestamp stays in place.")]
    public async Task Update_HostLetterCase_DoesNotClearLastTest()
    {
        // Arrange
        var service = CreateService(CurrentSmtp(DateTime.UtcNow));

        // Act
        await service.UpdateAsync(SmtpUpdate(host: "SMTP.EXAMPLE.COM"));

        // Assert
        _saved!.ContainsKey(EmailSystemSettingKeys.EmailLastSuccessfulTestAt).ShouldBeFalse();
        _saved[EmailSystemSettingKeys.EmailSmtpServer].ShouldBe("SMTP.EXAMPLE.COM");
    }

    [Fact(DisplayName = "When the username differs by letter case, the connection test timestamp is cleared.")]
    public async Task Update_UsernameLetterCase_ClearsLastTest()
    {
        // Arrange
        var service = CreateService(CurrentSmtp(DateTime.UtcNow));
        var update = SmtpUpdate() with { SmtpUsername = "User" };

        // Act
        await service.UpdateAsync(update);

        // Assert
        _saved![EmailSystemSettingKeys.EmailSmtpUsername].ShouldBe("User");
        _saved[EmailSystemSettingKeys.EmailLastSuccessfulTestAt].ShouldBeEmpty();
    }
}
