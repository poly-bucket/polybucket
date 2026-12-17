using System.Net;
using System.Net.Http.Headers;
using System.Net.Http.Json;
using System.Text;
using System.Text.Json;
using System.Text.Json.Nodes;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using PolyBucket.Email;
using Shouldly;

namespace PolyBucket.Api.Tests.Features.SystemSettings.SetupWizardSiteStep;

[Collection("TestCollection")]
public class SetupWizardSiteStepIntegrationTests : SystemSettingsHostTest
{
    public SetupWizardSiteStepIntegrationTests(TestCollectionFixture testFixture) : base(testFixture)
    {
    }

    public static IEnumerable<object[]> Profiles()
    {
        yield return new object[] { false, false, false, true, false };
        yield return new object[] { true, false, false, true, false };
        yield return new object[] { true, true, true, false, true };
    }

    [Theory(DisplayName = "When setup step 4 is saved, browsing, registration, downloads, and moderation follow that save.")]
    [MemberData(nameof(Profiles))]
    public async Task SetupWizardSiteStep_SavedProfile_DrivesTheAccessGates(
        bool allowPublicBrowsing,
        bool allowRegistration,
        bool allowAnonDownloads,
        bool reviewUploads,
        bool requireEmailVerification)
    {
        // Arrange
        await ResetStateAsync();
        var id = Guid.NewGuid().ToString("N")[..8];
        await SeedEmailVerificationAsync(!requireEmailVerification);
        var session = await AdminSessionAsync($"wizard-admin-{id}@polybucket.test");
        using var admin = session.Client;
        using var anonymous = AnonymousClient();

        // Act
        var email = await admin.PutAsJsonAsync("/api/system-settings/email", EmailBody(requireEmailVerification));
        var modelUpdate = await admin.PutAsync(
            "/api/system-settings/model-configuration",
            await ModelBodyAsync(admin, allowAnonDownloads, reviewUploads));
        var site = await admin.PostAsJsonAsync("/api/SystemSetup/site-settings", SiteBody(
            allowPublicBrowsing,
            allowRegistration,
            reviewUploads,
            requireEmailVerification));
        var models = await anonymous.GetAsync("/api/models");
        var register = await anonymous.PostAsJsonAsync("/api/auth/register", RegisterPayload(id));
        var download = await anonymous.GetAsync($"/api/models/{Guid.NewGuid()}/download");
        var upload = await UploadPublicModelAsync(admin, $"Wizard {id}");
        var emailBody = await email.Content.ReadAsStringAsync();
        var modelBody = await modelUpdate.Content.ReadAsStringAsync();
        var siteBody = await site.Content.ReadAsStringAsync();
        var registerBody = await register.Content.ReadAsStringAsync();
        var uploadBody = await upload.Content.ReadAsStringAsync();

        // Assert
        email.StatusCode.ShouldBe(HttpStatusCode.OK, emailBody);
        modelUpdate.StatusCode.ShouldBe(HttpStatusCode.OK, modelBody);
        site.StatusCode.ShouldBe(HttpStatusCode.OK, siteBody);
        using (var emailJson = JsonDocument.Parse(emailBody))
        {
            emailJson.RootElement.GetProperty("requireEmailVerification").GetBoolean()
                .ShouldBe(requireEmailVerification);
        }

        if (allowPublicBrowsing)
        {
            models.StatusCode.ShouldBe(HttpStatusCode.OK);
            AssertNoPrivateSiteMarker(models);
        }
        else
        {
            AssertPrivateSiteDenied(models);
        }

        if (allowRegistration)
        {
            register.StatusCode.ShouldBe(HttpStatusCode.OK, registerBody);
            using var registerJson = JsonDocument.Parse(registerBody);
            registerJson.RootElement.GetProperty("requiresEmailVerification").GetBoolean()
                .ShouldBe(requireEmailVerification);
        }
        else
        {
            register.StatusCode.ShouldBe(HttpStatusCode.Forbidden);
        }

        if (!allowPublicBrowsing)
        {
            AssertPrivateSiteDenied(download);
        }
        else if (!allowAnonDownloads)
        {
            download.StatusCode.ShouldBe(HttpStatusCode.Unauthorized);
            AssertNoPrivateSiteMarker(download);
        }
        else
        {
            download.StatusCode.ShouldBe(HttpStatusCode.NotFound);
            AssertNoPrivateSiteMarker(download);
        }

        upload.StatusCode.ShouldBe(HttpStatusCode.Created, uploadBody);
        var modelId = ExtractModelId(uploadBody);
        DbContext.ChangeTracker.Clear();
        var stored = await DbContext.Models.AsNoTracking().SingleAsync(model => model.Id == modelId);
        var record = await DbContext.ModelModerationRecords.AsNoTracking().SingleAsync(row => row.ModelId == modelId);
        if (reviewUploads)
        {
            stored.IsPublic.ShouldBeFalse();
            record.Status.ShouldBe(ModelModerationStatus.Pending);
        }
        else
        {
            stored.IsPublic.ShouldBeTrue();
            record.Status.ShouldBe(ModelModerationStatus.Approved);
        }
    }

    private async Task SeedEmailVerificationAsync(bool requireEmailVerification)
    {
        var testedAt = DateTime.UtcNow.AddMinutes(-5).ToString("O");
        DbContext.SystemSettings.AddRange(
            new SystemSetting { Key = EmailSystemSettingKeys.EmailTransport, Value = nameof(EmailTransportKind.Log) },
            new SystemSetting { Key = EmailSystemSettingKeys.EmailFromAddress, Value = "noreply@polybucket.test" },
            new SystemSetting { Key = EmailSystemSettingKeys.EmailFromName, Value = "PolyBucket" },
            new SystemSetting { Key = EmailSystemSettingKeys.EmailPublicBaseUrl, Value = "https://models.polybucket.test" },
            new SystemSetting { Key = EmailSystemSettingKeys.EmailRequireVerification, Value = requireEmailVerification ? "true" : "false" },
            new SystemSetting { Key = EmailSystemSettingKeys.EmailLastSuccessfulTestAt, Value = testedAt });
        await DbContext.SaveChangesAsync();
        DbContext.ChangeTracker.Clear();
        ServiceScope.ServiceProvider.GetRequiredService<IEmailSettingsResolver>().Invalidate();
    }

    private static object EmailBody(bool requireEmailVerification) => new
    {
        transport = "Log",
        smtpHost = "",
        smtpPort = 587,
        smtpSecurity = "Auto",
        smtpUsername = "",
        clearPassword = false,
        allowInvalidCertificates = false,
        fromAddress = "noreply@polybucket.test",
        fromName = "PolyBucket",
        publicBaseUrl = "https://models.polybucket.test",
        requireEmailVerification
    };

    private static object SiteBody(
        bool allowPublicBrowsing,
        bool allowRegistration,
        bool reviewUploads,
        bool requireEmailVerification) => new
    {
        siteName = "Wizard Site",
        siteDescription = "3D Model Repository",
        contactEmail = "admin@polybucket.test",
        allowPublicBrowsing,
        allowUserRegistration = allowRegistration,
        requireLoginForUpload = true,
        requireEmailVerification,
        disableEmailSettings = false,
        maxFileSizeBytes = 104857600,
        allowedFileTypes = ".stl,.obj",
        maxFilesPerUpload = 5,
        enableFileCompression = true,
        autoGeneratePreviews = true,
        defaultModelPrivacy = "Public",
        autoApproveModels = !reviewUploads,
        requireModeration = reviewUploads,
        defaultUserRole = "User",
        allowCustomRoles = false,
        maxFailedLoginAttempts = 5,
        lockoutDurationMinutes = 15,
        requireStrongPasswords = true,
        passwordMinLength = 8,
        defaultTheme = "dark",
        defaultLanguage = "en",
        showAdvancedOptions = false,
        enableFederation = false,
        instanceName = "",
        instanceDescription = ""
    };

    private static async Task<StringContent> ModelBodyAsync(
        HttpClient admin,
        bool allowAnonDownloads,
        bool reviewUploads)
    {
        var current = await admin.GetAsync("/api/system-settings/model-configuration");
        current.EnsureSuccessStatusCode();
        var document = JsonNode.Parse(await current.Content.ReadAsStringAsync())!;
        var settings = document["settings"]!.AsObject();
        settings["allowAnonUploads"] = JsonValue.Create(false);
        settings["allowAnonDownloads"] = JsonValue.Create(allowAnonDownloads);
        settings["requireUploadModeration"] = JsonValue.Create(reviewUploads);
        settings["requireModeratorApproval"] = JsonValue.Create(reviewUploads);
        settings["autoApproveVerifiedUsers"] = JsonValue.Create(false);
        settings["enableModelComments"] = JsonValue.Create(true);
        settings["commentsDisabledMode"] = JsonValue.Create("ReadOnly");
        settings["enableModelLikes"] = JsonValue.Create(true);
        settings["enableModelCollections"] = JsonValue.Create(true);
        return new StringContent(settings.ToJsonString(), Encoding.UTF8, "application/json");
    }

    private static object RegisterPayload(string id) => new
    {
        email = $"reg{id}@polybucket.test",
        username = $"reg{id}",
        password = "Password123!",
        confirmPassword = "Password123!"
    };

    private static async Task<HttpResponseMessage> UploadPublicModelAsync(HttpClient client, string name)
    {
        var content = new MultipartFormDataContent();
        content.Add(new StringContent(name), "Name");
        content.Add(new StringContent("Needs approval"), "Description");
        content.Add(new StringContent("Public"), "Privacy");
        content.Add(new StringContent("CCBy4"), "License");
        var fileContent = new ByteArrayContent(Encoding.UTF8.GetBytes("solid test endsolid"));
        fileContent.Headers.ContentType = new MediaTypeHeaderValue("application/octet-stream");
        content.Add(fileContent, "Files", "test.stl");
        return await client.PostAsync("/api/models", content);
    }

    private static Guid ExtractModelId(string json)
    {
        using var doc = JsonDocument.Parse(json);
        foreach (var prop in doc.RootElement.EnumerateObject())
        {
            if (prop.NameEquals("model") && prop.Value.TryGetProperty("id", out var idProp))
            {
                return idProp.GetGuid();
            }
        }

        throw new InvalidOperationException("Model id not found in response");
    }
}
