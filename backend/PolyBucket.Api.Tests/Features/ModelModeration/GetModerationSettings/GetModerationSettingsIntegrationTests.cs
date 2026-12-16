using System.Net;
using System.Text.Json;
using PolyBucket.Api.Features.ACL.Domain;
using Shouldly;
using Xunit;

namespace PolyBucket.Api.Tests.Features.ModelModeration.GetModerationSettings;

[Collection("TestCollection")]
public class GetModerationSettingsIntegrationTests : ModelModerationIntegrationTest
{
    public GetModerationSettingsIntegrationTests(TestCollectionFixture testFixture) : base(testFixture)
    {
    }

    [Fact(DisplayName = "When the caller is anonymous, moderation settings return Unauthorized.")]
    public async Task GetModerationSettings_Anonymous_ReturnsUnauthorized()
    {
        // Arrange
        await ResetStateAsync();
        using var client = Factory.CreateClient();

        // Act
        var response = await client.GetAsync("/api/moderation/models/settings");

        // Assert
        response.StatusCode.ShouldBe(HttpStatusCode.Unauthorized);
    }

    [Fact(DisplayName = "When the caller has no queue permission, moderation settings return Forbidden.")]
    public async Task GetModerationSettings_WithoutPermission_ReturnsForbidden()
    {
        // Arrange
        await ResetStateAsync();
        var user = await CreateTestUser("settings-user@test.com", Password);
        using var client = await AuthorizedClient(user.Email);

        // Act
        var response = await client.GetAsync("/api/moderation/models/settings");

        // Assert
        response.StatusCode.ShouldBe(HttpStatusCode.Forbidden);
    }

    [Fact(DisplayName = "When the caller can view the queue, moderation settings match the saved flags.")]
    public async Task GetModerationSettings_WithPermission_ReturnsFlags()
    {
        // Arrange
        await ResetStateAsync();
        await SeedModerationSettingsAsync(requireModeration: true, autoApprove: false);
        await CreateUserWithPermissionsAsync("settings-viewer@test.com", PermissionConstants.MODERATION_VIEW_QUEUE);
        using var client = await AuthorizedClient("settings-viewer@test.com");

        // Act
        var response = await client.GetAsync("/api/moderation/models/settings");

        // Assert
        response.StatusCode.ShouldBe(HttpStatusCode.OK);
        using var document = JsonDocument.Parse(await response.Content.ReadAsStringAsync());
        var json = document.RootElement;
        json.GetProperty("requireModeration").GetBoolean().ShouldBeTrue();
        json.GetProperty("autoApproveModels").GetBoolean().ShouldBeFalse();
        json.GetProperty("requireUploadModeration").GetBoolean().ShouldBeTrue();
        json.GetProperty("requireModeratorApproval").GetBoolean().ShouldBeTrue();
    }
}
