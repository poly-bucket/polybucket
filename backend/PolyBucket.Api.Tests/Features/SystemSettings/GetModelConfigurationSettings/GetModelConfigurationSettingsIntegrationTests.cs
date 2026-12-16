using System.Net;
using Microsoft.EntityFrameworkCore;
using Shouldly;

namespace PolyBucket.Api.Tests.Features.SystemSettings.GetModelConfigurationSettings;

[Collection("TestCollection")]
public class GetModelConfigurationSettingsIntegrationTests : SystemSettingsHostTest
{
    public GetModelConfigurationSettingsIntegrationTests(TestCollectionFixture testFixture) : base(testFixture)
    {
    }

    [Fact(DisplayName = "When unauthenticated, GetModelConfigurationSettings returns the expected status.")]
    public async Task GetModelConfigurationSettings_Unauthenticated_ReturnsExpectedStatus()
    {
        // Arrange
        await ResetStateAsync();
        var client = Factory.CreateClient();
        var request = new HttpRequestMessage(HttpMethod.Get, "/api/system-settings/model-configuration");

        // Act
        var response = await client.SendAsync(request);

        // Assert
        response.StatusCode.ShouldBe(HttpStatusCode.OK);
    }

    [Fact(DisplayName = "When the model settings row is missing, GET model configuration returns BadRequest.")]
    public async Task GetModelConfigurationSettings_MissingRow_Returns400()
    {
        // Arrange
        await ResetStateAsync();
        DbContext.ModelSettings.RemoveRange(DbContext.ModelSettings);
        await DbContext.SaveChangesAsync();
        using var client = AnonymousClient();

        // Act
        var response = await client.GetAsync("/api/system-settings/model-configuration");

        // Assert
        response.StatusCode.ShouldBe(HttpStatusCode.BadRequest);
    }
}
