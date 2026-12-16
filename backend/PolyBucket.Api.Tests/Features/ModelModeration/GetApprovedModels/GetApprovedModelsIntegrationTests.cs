using System.Net;
using System.Text.Json;
using PolyBucket.Api.Features.ACL.Domain;
using Shouldly;
using Xunit;

namespace PolyBucket.Api.Tests.Features.ModelModeration.GetApprovedModels;

[Collection("TestCollection")]
public class GetApprovedModelsIntegrationTests : ModelModerationIntegrationTest
{
    public GetApprovedModelsIntegrationTests(TestCollectionFixture testFixture) : base(testFixture)
    {
    }

    [Fact(DisplayName = "When the caller is anonymous, the approved list returns Unauthorized.")]
    public async Task GetApprovedModels_Anonymous_ReturnsUnauthorized()
    {
        // Arrange
        await ResetStateAsync();
        using var client = Factory.CreateClient();

        // Act
        var response = await client.GetAsync("/api/moderation/models/approved?page=1&pageSize=20");

        // Assert
        response.StatusCode.ShouldBe(HttpStatusCode.Unauthorized);
    }

    [Fact(DisplayName = "When the caller has no queue permission, the approved list returns Forbidden.")]
    public async Task GetApprovedModels_WithoutPermission_ReturnsForbidden()
    {
        // Arrange
        await ResetStateAsync();
        var user = await CreateTestUser("approved-user@test.com", Password);
        using var client = await AuthorizedClient(user.Email);

        // Act
        var response = await client.GetAsync("/api/moderation/models/approved?page=1&pageSize=20");

        // Assert
        response.StatusCode.ShouldBe(HttpStatusCode.Forbidden);
    }

    [Fact(DisplayName = "The approved list includes a human approval and omits rows with no reviewer.")]
    public async Task GetApprovedModels_WithPermission_ReturnsReviewedApprovals()
    {
        // Arrange
        await ResetStateAsync();
        var library = await SeedLibraryAsync();
        await CreateUserWithPermissionsAsync("approved-viewer@test.com", PermissionConstants.MODERATION_VIEW_QUEUE);
        using var client = await AuthorizedClient("approved-viewer@test.com");

        // Act
        var response = await client.GetAsync("/api/moderation/models/approved?page=1&pageSize=20");

        // Assert
        response.StatusCode.ShouldBe(HttpStatusCode.OK);
        var body = await response.Content.ReadAsStringAsync();
        using var document = JsonDocument.Parse(body);
        var json = document.RootElement;
        json.GetProperty("totalCount").GetInt32().ShouldBe(1);
        body.ShouldContain(library.ApprovedByReviewer.Name);
        body.ShouldContain(library.Reviewer.Username);
        body.ShouldNotContain(library.ApprovedWithoutReviewer.Name);
        body.ShouldNotContain(library.PendingPublic.Name);
        body.ShouldNotContain(library.Rejected.Name);
    }

    [Fact(DisplayName = "A page past the last approved page is empty and keeps the total count.")]
    public async Task GetApprovedModels_PagePastEnd_ReturnsEmptyPage()
    {
        // Arrange
        await ResetStateAsync();
        await SeedLibraryAsync();
        await CreateUserWithPermissionsAsync("approved-page@test.com", PermissionConstants.MODERATION_VIEW_QUEUE);
        using var client = await AuthorizedClient("approved-page@test.com");

        // Act
        var response = await client.GetAsync("/api/moderation/models/approved?page=2&pageSize=20");

        // Assert
        response.StatusCode.ShouldBe(HttpStatusCode.OK);
        var json = await ReadJsonAsync(response);
        json.GetProperty("items").GetArrayLength().ShouldBe(0);
        json.GetProperty("totalCount").GetInt32().ShouldBe(1);
    }
}
