using System.Net;
using PolyBucket.Api.Features.ACL.Domain;
using Shouldly;
using Xunit;

namespace PolyBucket.Api.Tests.Features.ModelModeration.GetModelForModeration;

[Collection("TestCollection")]
public class GetModelForModerationIntegrationTests : ModelModerationIntegrationTest
{
    public GetModelForModerationIntegrationTests(TestCollectionFixture testFixture) : base(testFixture)
    {
    }

    [Fact(DisplayName = "When the caller is anonymous, the moderation model returns Unauthorized.")]
    public async Task GetModelForModeration_Anonymous_ReturnsUnauthorized()
    {
        // Arrange
        await ResetStateAsync();
        using var client = Factory.CreateClient();

        // Act
        var response = await client.GetAsync($"/api/moderation/models/{Guid.NewGuid()}");

        // Assert
        response.StatusCode.ShouldBe(HttpStatusCode.Unauthorized);
    }

    [Fact(DisplayName = "When the caller cannot edit models, the moderation model returns Forbidden.")]
    public async Task GetModelForModeration_WithoutEditPermission_ReturnsForbidden()
    {
        // Arrange
        await ResetStateAsync();
        var library = await SeedLibraryAsync();
        await CreateUserWithPermissionsAsync("read-one-view@test.com", PermissionConstants.MODERATION_VIEW_QUEUE);
        using var client = await AuthorizedClient("read-one-view@test.com");

        // Act
        var response = await client.GetAsync($"/api/moderation/models/{library.PendingPublic.Id}");

        // Assert
        response.StatusCode.ShouldBe(HttpStatusCode.Forbidden);
    }

    [Fact(DisplayName = "When the caller can edit models, the response omits author credentials.")]
    public async Task GetModelForModeration_WithEditPermission_ReturnsModel()
    {
        // Arrange
        await ResetStateAsync();
        var library = await SeedLibraryAsync();
        await CreateUserWithPermissionsAsync("read-one-editor@test.com", PermissionConstants.MODERATION_EDIT_MODELS);
        using var client = await AuthorizedClient("read-one-editor@test.com");

        // Act
        var response = await client.GetAsync($"/api/moderation/models/{library.PendingPublic.Id}");

        // Assert
        response.StatusCode.ShouldBe(HttpStatusCode.OK);
        var body = await response.Content.ReadAsStringAsync();
        body.ShouldContain(library.PendingPublic.Name);
        body.ShouldNotContain("passwordHash");
        body.ShouldNotContain(library.Author.PasswordHash);
    }

    [Fact(DisplayName = "When the model id is unknown, the moderation model returns NotFound.")]
    public async Task GetModelForModeration_Missing_ReturnsNotFound()
    {
        // Arrange
        await ResetStateAsync();
        await CreateUserWithPermissionsAsync("read-one-missing@test.com", PermissionConstants.MODERATION_EDIT_MODELS);
        using var client = await AuthorizedClient("read-one-missing@test.com");

        // Act
        var response = await client.GetAsync($"/api/moderation/models/{Guid.NewGuid()}");

        // Assert
        response.StatusCode.ShouldBe(HttpStatusCode.NotFound);
    }
}
