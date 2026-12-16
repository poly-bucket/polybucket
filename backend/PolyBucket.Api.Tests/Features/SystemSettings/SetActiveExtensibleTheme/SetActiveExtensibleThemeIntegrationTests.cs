using System.Net;
using Shouldly;
using Xunit;

namespace PolyBucket.Api.Tests.Features.SystemSettings.SetActiveExtensibleTheme;

[Collection("TestCollection")]
public class SetActiveExtensibleThemeIntegrationTests : SystemSettingsHostTest
{
    public SetActiveExtensibleThemeIntegrationTests(TestCollectionFixture testFixture) : base(testFixture)
    {
    }

    [Fact(DisplayName = "When unauthenticated, SetActiveExtensibleTheme returns the expected status.")]
    public async Task SetActiveExtensibleTheme_Unauthenticated_ReturnsExpectedStatus()
    {
        // Arrange
        await ResetStateAsync();
        var client = Factory.CreateClient();
        var request = new HttpRequestMessage(new HttpMethod("POST"), "/api/system-settings/extensible-theme/active/test-theme");

        // Act
        var response = await client.SendAsync(request);

        // Assert
        response.StatusCode.ShouldBe(HttpStatusCode.Unauthorized);
    }

    [Fact(DisplayName = "When the signed-in user is not an admin, set active extensible theme returns Forbidden.")]
    public async Task SetActiveExtensibleTheme_User_Returns403()
    {
        // Arrange
        await ResetStateAsync();
        using var client = await UserClientAsync("theme-active-user@polybucket.test");

        // Act
        var response = await client.PostAsync("/api/system-settings/extensible-theme/active/liquid-glass-default", null);

        // Assert
        response.StatusCode.ShouldBe(HttpStatusCode.Forbidden);
    }

    [Fact(DisplayName = "When the theme id is unknown, set active extensible theme returns BadRequest.")]
    public async Task SetActiveExtensibleTheme_UnknownTheme_Returns400()
    {
        // Arrange
        await ResetStateAsync();
        await SeedSetupAsync();
        var session = await AdminSessionAsync("theme-active-missing@polybucket.test");
        using var client = session.Client;

        // Act
        var response = await client.PostAsync("/api/system-settings/extensible-theme/active/missing-theme", null);

        // Assert
        response.StatusCode.ShouldBe(HttpStatusCode.BadRequest);
    }

    [Fact(DisplayName = "When the theme id is known, the public GET active theme returns that id.")]
    public async Task SetActiveExtensibleTheme_KnownTheme_IsReturnedByGet()
    {
        // Arrange
        await ResetStateAsync();
        await SeedSetupAsync(setup => setup.ActiveThemeId = "liquid-glass-default");
        var session = await AdminSessionAsync("theme-active-ok@polybucket.test");
        using var client = session.Client;
        using var anonymous = AnonymousClient();

        // Act
        var update = await client.PostAsync("/api/system-settings/extensible-theme/active/liquid-glass-default", null);
        var read = await anonymous.GetAsync("/api/system-settings/extensible-theme/active");

        // Assert
        update.StatusCode.ShouldBe(HttpStatusCode.OK);
        read.StatusCode.ShouldBe(HttpStatusCode.OK);
        (await ReadJsonAsync(read)).GetProperty("id").GetString().ShouldBe("liquid-glass-default");
    }
}
