using System.Net;
using System.Text.Json;
using PolyBucket.Api.Features.ACL.Domain;
using Shouldly;
using Xunit;

namespace PolyBucket.Api.Tests.Features.ModelModeration.GetRejectedModels;

[Collection("TestCollection")]
public class GetRejectedModelsIntegrationTests : ModelModerationIntegrationTest
{
    public GetRejectedModelsIntegrationTests(TestCollectionFixture testFixture) : base(testFixture)
    {
    }

    [Fact(DisplayName = "When the caller is anonymous, the rejected list returns Unauthorized.")]
    public async Task GetRejectedModels_Anonymous_ReturnsUnauthorized()
    {
        // Arrange
        await ResetStateAsync();
        using var client = Factory.CreateClient();

        // Act
        var response = await client.GetAsync("/api/moderation/models/rejected?page=1&pageSize=20");

        // Assert
        response.StatusCode.ShouldBe(HttpStatusCode.Unauthorized);
    }

    [Fact(DisplayName = "When the caller has no queue permission, the rejected list returns Forbidden.")]
    public async Task GetRejectedModels_WithoutPermission_ReturnsForbidden()
    {
        // Arrange
        await ResetStateAsync();
        var user = await CreateTestUser("rejected-user@test.com", Password);
        using var client = await AuthorizedClient(user.Email);

        // Act
        var response = await client.GetAsync("/api/moderation/models/rejected?page=1&pageSize=20");

        // Assert
        response.StatusCode.ShouldBe(HttpStatusCode.Forbidden);
    }

    [Fact(DisplayName = "The rejected list includes the reason and the reviewer, and omits other states.")]
    public async Task GetRejectedModels_WithPermission_ReturnsRejection()
    {
        // Arrange
        await ResetStateAsync();
        var library = await SeedLibraryAsync();
        await CreateUserWithPermissionsAsync("rejected-viewer@test.com", PermissionConstants.MODERATION_VIEW_QUEUE);
        using var client = await AuthorizedClient("rejected-viewer@test.com");

        // Act
        var response = await client.GetAsync("/api/moderation/models/rejected?page=1&pageSize=20");

        // Assert
        response.StatusCode.ShouldBe(HttpStatusCode.OK);
        var body = await response.Content.ReadAsStringAsync();
        using var document = JsonDocument.Parse(body);
        var json = document.RootElement;
        json.GetProperty("totalCount").GetInt32().ShouldBe(1);
        body.ShouldContain(library.Rejected.Name);
        body.ShouldContain("The mesh is not manifold.");
        body.ShouldContain(library.Reviewer.Username);
        body.ShouldNotContain(library.ApprovedByReviewer.Name);
        body.ShouldNotContain(library.PendingPublic.Name);
    }
}
