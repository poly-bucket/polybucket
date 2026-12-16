using System.Net;
using Microsoft.EntityFrameworkCore;
using Shouldly;

namespace PolyBucket.Api.Tests.Features.SystemSettings.UpdateModelConfigurationSettings;

[Collection("TestCollection")]
public class UpdateModelConfigurationSettingsIntegrationTests : SystemSettingsHostTest
{
    private const string ValidBody = """
        {"limitTotalModels":1000,"minDescriptionLength":10,"maxDescriptionLength":2000,"maxTagsPerModel":10,"maxModelsPerUser":100,"commentsDisabledMode":"Hidden","collectionsDisabledMode":"ReadOnly","maxCategoriesPerModel":3,"modelBackupRetentionDays":90,"modelArchiveThresholdDays":365}
        """;

    public UpdateModelConfigurationSettingsIntegrationTests(TestCollectionFixture testFixture) : base(testFixture)
    {
    }

    [Fact(DisplayName = "When unauthenticated, UpdateModelConfigurationSettings returns the expected status.")]
    public async Task UpdateModelConfigurationSettings_Unauthenticated_ReturnsExpectedStatus()
    {
        // Arrange
        await ResetStateAsync();
        var client = Factory.CreateClient();
        var request = new HttpRequestMessage(HttpMethod.Put, "/api/system-settings/model-configuration")
        {
            Content = Json(ValidBody)
        };

        // Act
        var response = await client.SendAsync(request);

        // Assert
        response.StatusCode.ShouldBe(HttpStatusCode.Unauthorized);
    }

    [Fact(DisplayName = "When the signed-in user is not an admin, update model configuration returns Forbidden.")]
    public async Task UpdateModelConfigurationSettings_User_Returns403()
    {
        // Arrange
        await ResetStateAsync();
        using var client = await UserClientAsync("model-config-user@polybucket.test");

        // Act
        var response = await client.PutAsync("/api/system-settings/model-configuration", Json(ValidBody));

        // Assert
        response.StatusCode.ShouldBe(HttpStatusCode.Forbidden);
    }

    [Fact(DisplayName = "When the caller has system settings and is not an admin, update model configuration returns Forbidden.")]
    public async Task UpdateModelConfigurationSettings_PermissionOnly_Returns403()
    {
        // Arrange
        await ResetStateAsync();
        using var client = await PermissionClientAsync("model-config-perm@polybucket.test");

        // Act
        var response = await client.PutAsync("/api/system-settings/model-configuration", Json(ValidBody));

        // Assert
        response.StatusCode.ShouldBe(HttpStatusCode.Forbidden);
    }

    [Fact(DisplayName = "When the model settings row is missing, update model configuration returns BadRequest.")]
    public async Task UpdateModelConfigurationSettings_MissingRow_Returns400()
    {
        // Arrange
        await ResetStateAsync();
        DbContext.ModelSettings.RemoveRange(DbContext.ModelSettings);
        await DbContext.SaveChangesAsync();
        var session = await AdminSessionAsync("model-config-missing@polybucket.test");
        using var client = session.Client;

        // Act
        var response = await client.PutAsync("/api/system-settings/model-configuration", Json(ValidBody));

        // Assert
        response.StatusCode.ShouldBe(HttpStatusCode.BadRequest);
    }

    [Fact(DisplayName = "When the comments or collections mode is unknown, update model configuration returns BadRequest.")]
    public async Task UpdateModelConfigurationSettings_UnknownMode_Returns400()
    {
        // Arrange
        await ResetStateAsync();
        var session = await AdminSessionAsync("model-config-mode@polybucket.test");
        using var client = session.Client;

        // Act
        var comments = await client.PutAsync("/api/system-settings/model-configuration", Json(ValidBody.Replace("Hidden", "Nope")));
        var collections = await client.PutAsync("/api/system-settings/model-configuration", Json(ValidBody.Replace("ReadOnly", "Nope")));

        // Assert
        comments.StatusCode.ShouldBe(HttpStatusCode.BadRequest);
        collections.StatusCode.ShouldBe(HttpStatusCode.BadRequest);
    }

    [Fact(DisplayName = "When model configuration is valid, the public GET returns the saved comments mode.")]
    public async Task UpdateModelConfigurationSettings_Valid_IsReturnedByGet()
    {
        // Arrange
        await ResetStateAsync();
        var session = await AdminSessionAsync("model-config-ok@polybucket.test");
        using var client = session.Client;
        using var anonymous = AnonymousClient();

        // Act
        var update = await client.PutAsync("/api/system-settings/model-configuration", Json(ValidBody));
        var read = await anonymous.GetAsync("/api/system-settings/model-configuration");

        // Assert
        update.StatusCode.ShouldBe(HttpStatusCode.OK);
        read.StatusCode.ShouldBe(HttpStatusCode.OK);
        (await ReadJsonAsync(read)).GetProperty("settings").GetProperty("commentsDisabledMode").GetString().ShouldBe("Hidden");
    }
}
