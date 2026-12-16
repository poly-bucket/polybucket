using System.Net;
using System.Text.Json;
using PolyBucket.Api.Tests.Features.Email;
using PolyBucket.Email.Templates;
using Shouldly;

namespace PolyBucket.Api.Tests.Features.Email.PreviewEmailTemplate;

[Collection("TestCollection")]
public class PreviewEmailTemplateIntegrationTests : EmailIntegrationTest
{
    public PreviewEmailTemplateIntegrationTests(TestCollectionFixture testFixture) : base(testFixture)
    {
    }

    [Fact(DisplayName = "When the caller is anonymous, GET /api/admin/email/templates/{key}/preview returns Unauthorized.")]
    public async Task PreviewEmailTemplate_Anonymous_ReturnsUnauthorized()
    {
        // Arrange
        await ResetStateAsync();
        using var client = Factory.CreateClient();

        // Act
        var response = await client.GetAsync(PreviewUrl(nameof(EmailTemplateKey.Test)));

        // Assert
        response.StatusCode.ShouldBe(HttpStatusCode.Unauthorized);
    }

    [Fact(DisplayName = "When the caller lacks system settings, template preview returns Forbidden.")]
    public async Task PreviewEmailTemplate_User_ReturnsForbidden()
    {
        // Arrange
        await ResetStateAsync();
        using var client = await ClientFor("preview-user@polybucket.test", "User");

        // Act
        var response = await client.GetAsync(PreviewUrl(nameof(EmailTemplateKey.Test)));

        // Assert
        response.StatusCode.ShouldBe(HttpStatusCode.Forbidden);
    }

    [Fact(DisplayName = "When the extra role has system settings, template preview returns Ok.")]
    public async Task PreviewEmailTemplate_ExtraRole_ReturnsOk()
    {
        // Arrange
        await ResetStateAsync();
        using var client = await ClientWithSystemSettingsPermission("preview-extra@polybucket.test");

        // Act
        var response = await client.GetAsync(PreviewUrl(nameof(EmailTemplateKey.Welcome)));

        // Assert
        response.StatusCode.ShouldBe(HttpStatusCode.OK);
    }

    [Fact(DisplayName = "When a known template is previewed, the sample model is rendered and the caller address is absent.")]
    public async Task PreviewEmailTemplate_KnownKeys_RenderSampleModel()
    {
        // Arrange
        await ResetStateAsync();
        var (client, admin) = await AdminClient("preview-admin@polybucket.test");
        using var _client = client;

        // Act
        foreach (var key in Enum.GetValues<EmailTemplateKey>())
        {
            var response = await client.GetAsync(PreviewUrl(key.ToString()));

            // Assert
            response.StatusCode.ShouldBe(HttpStatusCode.OK);
            using var doc = JsonDocument.Parse(await response.Content.ReadAsStringAsync());
            var subject = doc.RootElement.GetProperty("subject").GetString();
            var html = doc.RootElement.GetProperty("htmlBody").GetString();
            var text = doc.RootElement.GetProperty("textBody").GetString();
            subject.ShouldNotBeNullOrWhiteSpace();
            html.ShouldNotBeNullOrWhiteSpace();
            text.ShouldNotBeNullOrWhiteSpace();
            html.ShouldNotContain(admin.Email);
            text.ShouldNotContain(admin.Email);
            var rendered = html + text;
            foreach (var sample in EmailTemplateCatalog.Templates[key].SampleModel.Values)
            {
                rendered.ShouldContain(sample);
            }
        }
    }

    [Fact(DisplayName = "When the template key is not in the enum, preview returns BadRequest.")]
    public async Task PreviewEmailTemplate_UnknownKey_ReturnsBadRequest()
    {
        // Arrange
        await ResetStateAsync();
        var (client, _) = await AdminClient("preview-unknown@polybucket.test");
        using var _client = client;

        // Act
        var response = await client.GetAsync(PreviewUrl("NotATemplate"));

        // Assert
        response.StatusCode.ShouldBe(HttpStatusCode.BadRequest);
    }
}
