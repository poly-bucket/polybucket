using System.Net;
using System.Net.Http.Headers;
using System.Net.Http.Json;
using System.Text.Json;
using PolyBucket.Api.Tests.Features.Email;
using Shouldly;

namespace PolyBucket.Api.Tests.Features.Email.TestEmailConfiguration;

[Collection("TestCollection")]
public class TestEmailConfigurationIntegrationTests : EmailIntegrationTest
{
    public TestEmailConfigurationIntegrationTests(TestCollectionFixture testFixture) : base(testFixture)
    {
    }

    [Fact(DisplayName = "When the caller is anonymous, POST /api/system-settings/email/test returns Unauthorized.")]
    public async Task TestEmailConfiguration_Anonymous_ReturnsUnauthorized()
    {
        // Arrange
        await ResetStateAsync();
        using var client = Factory.CreateClient();

        // Act
        var response = await client.PostAsJsonAsync(TestUrl, new { testEmailAddress = "anon@polybucket.test" });

        // Assert
        response.StatusCode.ShouldBe(HttpStatusCode.Unauthorized);
    }

    [Fact(DisplayName = "When the caller lacks system settings, the test email endpoint returns Forbidden.")]
    public async Task TestEmailConfiguration_User_ReturnsForbidden()
    {
        // Arrange
        await ResetStateAsync();
        using var client = await ClientFor("test-mail-user@polybucket.test", "User");

        // Act
        var response = await client.PostAsJsonAsync(TestUrl, new { testEmailAddress = "user@polybucket.test" });

        // Assert
        response.StatusCode.ShouldBe(HttpStatusCode.Forbidden);
    }

    [Fact(DisplayName = "When the extra role has system settings, the test email endpoint returns Ok.")]
    public async Task TestEmailConfiguration_ExtraRole_ReturnsOk()
    {
        // Arrange
        await ResetStateAsync();
        using var client = await ClientWithSystemSettingsPermission("test-mail-extra@polybucket.test");

        // Act
        var response = await client.PostAsJsonAsync(TestUrl, new { testEmailAddress = "extra@polybucket.test" });

        // Assert
        response.StatusCode.ShouldBe(HttpStatusCode.OK);
    }

    [Fact(DisplayName = "When the test address is missing, blank, invalid, or too long, the endpoint returns BadRequest and sends nothing.")]
    public async Task TestEmailConfiguration_InvalidAddress_ReturnsBadRequest()
    {
        // Arrange
        await ResetStateAsync();
        var (client, _) = await AdminClient("test-mail-invalid@polybucket.test");
        using var _client = client;
        var tooLong = new string('a', 309) + "@example.com";

        // Act
        var missing = await client.PostAsync(TestUrl, NullJson());
        var blank = await client.PostAsJsonAsync(TestUrl, new { testEmailAddress = "" });
        var invalid = await client.PostAsJsonAsync(TestUrl, new { testEmailAddress = "not-an-email" });
        var longAddress = await client.PostAsJsonAsync(TestUrl, new { testEmailAddress = tooLong });

        // Assert
        missing.StatusCode.ShouldBe(HttpStatusCode.BadRequest);
        blank.StatusCode.ShouldBe(HttpStatusCode.BadRequest);
        invalid.StatusCode.ShouldBe(HttpStatusCode.BadRequest);
        tooLong.Length.ShouldBe(321);
        longAddress.StatusCode.ShouldBe(HttpStatusCode.BadRequest);
        Factory.EmailTransport.Sent.ShouldBeEmpty();
    }

    [Fact(DisplayName = "When delivery is disabled, the test returns Ok and fails at the configuration stage.")]
    public async Task TestEmailConfiguration_Disabled_FailsAtConfiguration()
    {
        // Arrange
        await ResetStateAsync();
        var (client, _) = await AdminClient("test-mail-off@polybucket.test");
        using var _client = client;

        // Act
        var response = await client.PostAsJsonAsync(TestUrl, new { testEmailAddress = "off@polybucket.test" });

        // Assert
        response.StatusCode.ShouldBe(HttpStatusCode.OK);
        using var doc = JsonDocument.Parse(await response.Content.ReadAsStringAsync());
        doc.RootElement.GetProperty("success").GetBoolean().ShouldBeFalse();
        var stages = doc.RootElement.GetProperty("stages");
        stages.GetArrayLength().ShouldBe(1);
        stages[0].GetProperty("stage").GetString().ShouldBe("Configuration");
        stages[0].GetProperty("success").GetBoolean().ShouldBeFalse();
        Factory.EmailTransport.Sent.ShouldBeEmpty();
    }

    [Fact(DisplayName = "When the log transport is enabled, a padded address is trimmed, the test is recorded, and the body has no SMTP password.")]
    public async Task TestEmailConfiguration_LogTransport_TrimsAndRecords()
    {
        // Arrange
        await ResetStateAsync();
        var (client, _) = await AdminClient("test-mail-log@polybucket.test");
        using var _client = client;
        await EnableLogEmailAsync();

        // Act
        var response = await client.PostAsJsonAsync(TestUrl, new { testEmailAddress = "  admin@polybucket.test  " });

        // Assert
        response.StatusCode.ShouldBe(HttpStatusCode.OK);
        var json = await response.Content.ReadAsStringAsync();
        json.ShouldNotContain("smtpPassword");
        using var doc = JsonDocument.Parse(json);
        doc.RootElement.GetProperty("success").GetBoolean().ShouldBeTrue();
        Factory.EmailTransport.SentTo("admin@polybucket.test").ShouldHaveSingleItem();
        (await EmailSettingAsync(EmailSystemSettingKeys.EmailLastSuccessfulTestAt)).ShouldNotBeNullOrWhiteSpace();
    }

    [Fact(DisplayName = "When the email subsystem is disabled, the test fails at configuration even if a transport is stored.")]
    public async Task TestEmailConfiguration_SubsystemDisabled_FailsAtConfiguration()
    {
        // Arrange
        await ResetStateAsync();
        var (client, _) = await AdminClient("test-mail-subsystem@polybucket.test");
        using var _client = client;
        await EnableLogEmailAsync();
        await DisableEmailSubsystemAsync();

        // Act
        var response = await client.PostAsJsonAsync(TestUrl, new { testEmailAddress = "subsystem@polybucket.test" });

        // Assert
        response.StatusCode.ShouldBe(HttpStatusCode.OK);
        using var doc = JsonDocument.Parse(await response.Content.ReadAsStringAsync());
        doc.RootElement.GetProperty("success").GetBoolean().ShouldBeFalse();
        var stages = doc.RootElement.GetProperty("stages");
        stages.GetArrayLength().ShouldBe(1);
        stages[0].GetProperty("stage").GetString().ShouldBe("Configuration");
        Factory.EmailTransport.Sent.ShouldBeEmpty();
    }

    [Fact(DisplayName = "When the strict rate limit is exceeded, the test email endpoint returns 429.")]
    public async Task TestEmailConfiguration_ExceedingStrictLimit_Returns429()
    {
        // Arrange
        await ResetStateAsync();
        var (admin, _) = await AdminClient("test-mail-rate@polybucket.test");
        using var adminClient = admin;
        var token = admin.DefaultRequestHeaders.Authorization!.Parameter!;
        Environment.SetEnvironmentVariable("POLYBUCKET_FORCE_RATE_LIMIT", "true");
        Environment.SetEnvironmentVariable("RateLimiting__Enabled", "true");
        Environment.SetEnvironmentVariable("RateLimiting__AuthStrict__PermitLimit", "2");
        Environment.SetEnvironmentVariable("RateLimiting__AuthStrict__WindowSeconds", "60");
        try
        {
            await using var limitedFactory = Factory.WithWebHostBuilder(_ => { });
            var client = limitedFactory.CreateClient();
            client.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue("Bearer", token);
            var body = new { testEmailAddress = "rate@polybucket.test" };

            // Act
            var first = await client.PostAsJsonAsync(TestUrl, body);
            var second = await client.PostAsJsonAsync(TestUrl, body);
            var third = await client.PostAsJsonAsync(TestUrl, body);

            // Assert
            first.StatusCode.ShouldNotBe(HttpStatusCode.TooManyRequests);
            second.StatusCode.ShouldNotBe(HttpStatusCode.TooManyRequests);
            third.StatusCode.ShouldBe(HttpStatusCode.TooManyRequests);
            third.Headers.Contains("Retry-After").ShouldBeTrue();
        }
        finally
        {
            Environment.SetEnvironmentVariable("POLYBUCKET_FORCE_RATE_LIMIT", null);
            Environment.SetEnvironmentVariable("RateLimiting__Enabled", null);
            Environment.SetEnvironmentVariable("RateLimiting__AuthStrict__PermitLimit", null);
            Environment.SetEnvironmentVariable("RateLimiting__AuthStrict__WindowSeconds", null);
        }
    }
}
