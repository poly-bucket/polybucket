using System.Net;
using Shouldly;
using Xunit;

namespace PolyBucket.Api.Tests.Features.SystemSettings.ResetExtensibleTheme;

[Collection("TestCollection")]
public class ResetExtensibleThemeIntegrationTests : SystemSettingsHostTest
{
    public ResetExtensibleThemeIntegrationTests(TestCollectionFixture testFixture) : base(testFixture)
    {
    }

    [Fact(DisplayName = "When unauthenticated, ResetExtensibleTheme returns the expected status.")]
    public async Task ResetExtensibleTheme_Unauthenticated_ReturnsExpectedStatus()
    {
        // Arrange
        await ResetStateAsync();
        var client = Factory.CreateClient();
        var request = new HttpRequestMessage(new HttpMethod("POST"), "/api/system-settings/extensible-theme/reset");

        // Act
        var response = await client.SendAsync(request);

        // Assert
        response.StatusCode.ShouldBe(HttpStatusCode.Unauthorized);
    }

    [Fact(DisplayName = "When the signed-in user is not an admin, reset extensible theme returns Forbidden.")]
    public async Task ResetExtensibleTheme_User_Returns403()
    {
        // Arrange
        await ResetStateAsync();
        using var client = await UserClientAsync("theme-reset-user@polybucket.test");

        // Act
        var response = await client.PostAsync("/api/system-settings/extensible-theme/reset", null);

        // Assert
        response.StatusCode.ShouldBe(HttpStatusCode.Forbidden);
    }

    [Fact(DisplayName = "When an admin resets the theme, the public GET active theme returns the default theme.")]
    public async Task ResetExtensibleTheme_Admin_ReturnsDefaultTheme()
    {
        // Arrange
        await ResetStateAsync();
        await SeedSetupAsync(setup => setup.ActiveThemeId = "liquid-glass-default");
        var session = await AdminSessionAsync("theme-reset-admin@polybucket.test");
        using var client = session.Client;
        using var anonymous = AnonymousClient();

        // Act
        var reset = await client.PostAsync("/api/system-settings/extensible-theme/reset", null);
        var read = await anonymous.GetAsync("/api/system-settings/extensible-theme/active");

        // Assert
        reset.StatusCode.ShouldBe(HttpStatusCode.OK);
        read.StatusCode.ShouldBe(HttpStatusCode.OK);
        (await ReadJsonAsync(read)).GetProperty("id").GetString().ShouldBe("liquid-glass-default");
    }
}
