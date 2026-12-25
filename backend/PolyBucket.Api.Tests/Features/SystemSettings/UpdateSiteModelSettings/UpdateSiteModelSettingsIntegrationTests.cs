using System.Net;
using Shouldly;

namespace PolyBucket.Api.Tests.Features.SystemSettings.UpdateSiteModelSettings;

[Collection("TestCollection")]
public class UpdateSiteModelSettingsIntegrationTests : SystemSettingsHostTest
{
    public UpdateSiteModelSettingsIntegrationTests(TestCollectionFixture testFixture) : base(testFixture)
    {
    }

    [Fact(DisplayName = "When unauthenticated, UpdateSiteModelSettings returns the expected status.")]
    public async Task UpdateSiteModelSettings_Unauthenticated_ReturnsExpectedStatus()
    {
        // Arrange
        await ResetStateAsync();
        var client = Factory.CreateClient();
        var request = new HttpRequestMessage(HttpMethod.Put, "/api/system-settings/model-settings")
        {
            Content = Json(Body("Public"))
        };

        // Act
        var response = await client.SendAsync(request);

        // Assert
        response.StatusCode.ShouldBe(HttpStatusCode.Unauthorized);
    }

    [Fact(DisplayName = "When the signed-in user is not an admin, update site model settings returns Forbidden.")]
    public async Task UpdateSiteModelSettings_User_Returns403()
    {
        // Arrange
        await ResetStateAsync();
        using var client = await UserClientAsync("site-model-user@polybucket.test");

        // Act
        var response = await client.PutAsync("/api/system-settings/model-settings", Json(Body("Public")));

        // Assert
        response.StatusCode.ShouldBe(HttpStatusCode.Forbidden);
    }

    [Fact(DisplayName = "When the caller has system settings without the Admin role, update site model settings is authorized.")]
    public async Task UpdateSiteModelSettings_PermissionOnly_IsAuthorized()
    {
        // Arrange
        await ResetStateAsync();
        using var client = await PermissionClientAsync("site-model-perm@polybucket.test");

        // Act
        var response = await client.PutAsync("/api/system-settings/model-settings", Json(Body("Public")));

        // Assert
        response.StatusCode.ShouldNotBe(HttpStatusCode.Unauthorized);
        response.StatusCode.ShouldNotBe(HttpStatusCode.Forbidden);
    }

    [Fact(DisplayName = "When no setup row exists, update site model settings returns BadRequest.")]
    public async Task UpdateSiteModelSettings_NoRow_Returns400()
    {
        // Arrange
        await ResetStateAsync();
        var session = await AdminSessionAsync("site-model-missing@polybucket.test");
        using var client = session.Client;

        // Act
        var response = await client.PutAsync("/api/system-settings/model-settings", Json(Body("Public")));

        // Assert
        response.StatusCode.ShouldBe(HttpStatusCode.BadRequest);
    }

    [Fact(DisplayName = "When the privacy value is unknown, update site model settings returns BadRequest.")]
    public async Task UpdateSiteModelSettings_UnknownPrivacy_Returns400()
    {
        // Arrange
        await ResetStateAsync();
        await SeedSetupAsync();
        var session = await AdminSessionAsync("site-model-privacy@polybucket.test");
        using var client = session.Client;

        // Act
        var response = await client.PutAsync("/api/system-settings/model-settings", Json(Body("Nope")));

        // Assert
        response.StatusCode.ShouldBe(HttpStatusCode.BadRequest);
    }

    [Fact(DisplayName = "When the privacy value is valid, the public GET returns that privacy.")]
    public async Task UpdateSiteModelSettings_Valid_IsReturnedByGet()
    {
        // Arrange
        await ResetStateAsync();
        await SeedSetupAsync();
        var session = await AdminSessionAsync("site-model-ok@polybucket.test");
        using var client = session.Client;
        using var anonymous = AnonymousClient();

        // Act
        var update = await client.PutAsync("/api/system-settings/model-settings", Json(Body("Unlisted")));
        var read = await anonymous.GetAsync("/api/system-settings/model-settings");

        // Assert
        update.StatusCode.ShouldBe(HttpStatusCode.OK);
        read.StatusCode.ShouldBe(HttpStatusCode.OK);
        (await ReadJsonAsync(read)).GetProperty("settings").GetProperty("defaultModelPrivacy").GetString().ShouldBe("Unlisted");
    }

    private static string Body(string privacy) => $$"""
        {"maxFileSizeBytes":104857600,"allowedFileTypes":".stl","maxFilesPerUpload":5,"defaultModelPrivacy":"{{privacy}}"}
        """;
}
