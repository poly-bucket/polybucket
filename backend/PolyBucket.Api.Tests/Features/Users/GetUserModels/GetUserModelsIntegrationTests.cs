using System.Net;
using System.Net.Http.Headers;
using System.Text.Json;
using PolyBucket.Api.Tests.Features.ACL;
using PolyBucket.Database.Entities.Models.Enums;
using Shouldly;
using Xunit;

namespace PolyBucket.Api.Tests.Features.Users.GetUserModels;

[Collection("TestCollection")]
public class GetUserModelsIntegrationTests : BaseIntegrationTest
{
    public GetUserModelsIntegrationTests(TestCollectionFixture testFixture) : base(testFixture)
    {
    }

    [Fact(DisplayName = "When the profile is private, a stranger receives 403 for user models.")]
    public async Task GetUserModels_PrivateProfile_ReturnsForbidden()
    {
        // Arrange
        await ResetStateAsync();
        var owner = await CreateTestUser("models-private@test.com");
        owner.IsProfilePublic = false;
        await DbContext.SaveChangesAsync();
        var stranger = await CreateTestUser("models-stranger@test.com");
        var client = await ClientFor(stranger.Email);

        // Act
        var response = await client.GetAsync($"/api/users/models/{owner.Username}/models/public");

        // Assert
        response.StatusCode.ShouldBe(HttpStatusCode.Forbidden);
    }

    [Fact(DisplayName = "When the owner requests models, a private model is included.")]
    public async Task GetUserModels_Owner_SeesPrivateModel()
    {
        // Arrange
        await ResetStateAsync();
        var owner = await CreateTestUser("models-owner@test.com");
        var model = await ModelFactory.CreateTestModel(owner.Id);
        model.Privacy = PrivacySettings.Private;
        model.Name = "Owner private model";
        await DbContext.SaveChangesAsync();
        var client = await ClientFor(owner.Email);

        // Act
        var response = await client.GetAsync($"/api/users/models/{owner.Username}/models/public");

        // Assert
        (await Names(response)).ShouldContain("Owner private model");
    }

    [Fact(DisplayName = "When a stranger requests models, only public models are returned.")]
    public async Task GetUserModels_Stranger_SeesPublicOnly()
    {
        // Arrange
        await ResetStateAsync();
        var owner = await CreateTestUser("models-public@test.com");
        var visible = await ModelFactory.CreateTestModel(owner.Id);
        visible.Name = "Public model";
        visible.Privacy = PrivacySettings.Public;
        var hidden = await ModelFactory.CreateTestModel(owner.Id);
        hidden.Name = "Hidden model";
        hidden.Privacy = PrivacySettings.Private;
        await DbContext.SaveChangesAsync();
        var stranger = await CreateTestUser("models-public-stranger@test.com");
        var client = await ClientFor(stranger.Email);

        // Act
        var response = await client.GetAsync($"/api/users/models/{owner.Username}/models/public");

        // Assert
        var names = await Names(response);
        names.ShouldContain("Public model");
        names.ShouldNotContain("Hidden model");
    }

    [Fact(DisplayName = "When an admin requests models, a private model is included.")]
    public async Task GetUserModels_Admin_SeesPrivateModel()
    {
        // Arrange
        await ResetStateAsync();
        var owner = await CreateTestUser("models-admin-owner@test.com");
        var model = await ModelFactory.CreateTestModel(owner.Id);
        model.Privacy = PrivacySettings.Private;
        model.Name = "Admin private model";
        await DbContext.SaveChangesAsync();
        var admin = await CreateTestUser("models-admin@test.com");
        var adminRole = await AclIntegrationUsers.RequireRole(DbContext, "Admin");
        await AclIntegrationUsers.SetPrimaryRole(DbContext, admin.Id, adminRole.Id);
        var client = await ClientFor(admin.Email);

        // Act
        var response = await client.GetAsync($"/api/users/models/{owner.Username}/models/public");

        // Assert
        (await Names(response)).ShouldContain("Admin private model");
    }

    [Fact(DisplayName = "When the username does not exist, user models returns 404.")]
    public async Task GetUserModels_UnknownUser_ReturnsNotFound()
    {
        // Arrange
        await ResetStateAsync();
        var client = Factory.CreateClient();

        // Act
        var response = await client.GetAsync("/api/users/models/missing-user-name/models/public");

        // Assert
        response.StatusCode.ShouldBe(HttpStatusCode.NotFound);
    }

    private static async Task<List<string>> Names(HttpResponseMessage response)
    {
        response.StatusCode.ShouldBe(HttpStatusCode.OK);
        using var document = JsonDocument.Parse(await response.Content.ReadAsStringAsync());
        return document.RootElement.GetProperty("models").EnumerateArray()
            .Select(item => item.GetProperty("name").GetString()!)
            .ToList();
    }

    private async Task<HttpClient> ClientFor(string email)
    {
        var client = Factory.CreateClient();
        var token = await GetAuthTokenWithClient(client, email, "TestPassword123!");
        client.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue("Bearer", token);
        return client;
    }
}
