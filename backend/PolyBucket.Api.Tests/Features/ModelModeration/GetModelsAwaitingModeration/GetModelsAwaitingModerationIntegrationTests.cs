using System.Net;
using System.Text.Json;
using PolyBucket.Api.Features.ACL.Domain;
using Shouldly;
using Xunit;

namespace PolyBucket.Api.Tests.Features.ModelModeration.GetModelsAwaitingModeration;

[Collection("TestCollection")]
public class GetModelsAwaitingModerationIntegrationTests : ModelModerationIntegrationTest
{
    public GetModelsAwaitingModerationIntegrationTests(TestCollectionFixture testFixture) : base(testFixture)
    {
    }

    [Fact(DisplayName = "When the caller is anonymous, the queue returns Unauthorized.")]
    public async Task GetModelsAwaitingModeration_Anonymous_ReturnsUnauthorized()
    {
        // Arrange
        await ResetStateAsync();
        using var client = Factory.CreateClient();

        // Act
        var response = await client.GetAsync("/api/moderation/models?page=1&pageSize=20");

        // Assert
        response.StatusCode.ShouldBe(HttpStatusCode.Unauthorized);
    }

    [Fact(DisplayName = "When the caller has no queue permission, the queue returns Forbidden.")]
    public async Task GetModelsAwaitingModeration_WithoutPermission_ReturnsForbidden()
    {
        // Arrange
        await ResetStateAsync();
        var user = await CreateTestUser("queue-user@test.com", Password);
        using var client = await AuthorizedClient(user.Email);

        // Act
        var response = await client.GetAsync("/api/moderation/models?page=1&pageSize=20");

        // Assert
        response.StatusCode.ShouldBe(HttpStatusCode.Forbidden);
    }

    [Fact(DisplayName = "When the caller can view the queue, only non-deleted pending models are returned.")]
    public async Task GetModelsAwaitingModeration_WithPermission_ReturnsPendingModels()
    {
        // Arrange
        await ResetStateAsync();
        var library = await SeedLibraryAsync();
        await CreateUserWithPermissionsAsync("queue-viewer@test.com", PermissionConstants.MODERATION_VIEW_QUEUE);
        using var client = await AuthorizedClient("queue-viewer@test.com");

        // Act
        var response = await client.GetAsync("/api/moderation/models?page=1&pageSize=20");

        // Assert
        response.StatusCode.ShouldBe(HttpStatusCode.OK);
        var body = await response.Content.ReadAsStringAsync();
        using var document = JsonDocument.Parse(body);
        var json = document.RootElement;
        json.GetProperty("totalCount").GetInt32().ShouldBe(2);
        body.ShouldContain(library.PendingPublic.Name);
        body.ShouldContain(library.PendingPrivate.Name);
        body.ShouldNotContain(library.ApprovedByReviewer.Name);
        body.ShouldNotContain(library.ApprovedWithoutReviewer.Name);
        body.ShouldNotContain(library.Rejected.Name);
        body.ShouldNotContain(library.DeletedPending.Name);
    }

    [Theory(DisplayName = "Invalid queue pagination returns BadRequest.")]
    [InlineData(0, 20)]
    [InlineData(1, 0)]
    [InlineData(1, 101)]
    public async Task GetModelsAwaitingModeration_InvalidPaging_ReturnsBadRequest(int page, int pageSize)
    {
        // Arrange
        await ResetStateAsync();
        await CreateUserWithPermissionsAsync("queue-paging@test.com", PermissionConstants.MODERATION_VIEW_QUEUE);
        using var client = await AuthorizedClient("queue-paging@test.com");

        // Act
        var response = await client.GetAsync($"/api/moderation/models?page={page}&pageSize={pageSize}");

        // Assert
        response.StatusCode.ShouldBe(HttpStatusCode.BadRequest);
    }

    [Fact(DisplayName = "When no models are pending, the queue is empty.")]
    public async Task GetModelsAwaitingModeration_Empty_ReturnsZero()
    {
        // Arrange
        await ResetStateAsync();
        await CreateUserWithPermissionsAsync("queue-empty@test.com", PermissionConstants.MODERATION_VIEW_QUEUE);
        using var client = await AuthorizedClient("queue-empty@test.com");

        // Act
        var response = await client.GetAsync("/api/moderation/models?page=1&pageSize=20");

        // Assert
        response.StatusCode.ShouldBe(HttpStatusCode.OK);
        var json = await ReadJsonAsync(response);
        json.GetProperty("totalCount").GetInt32().ShouldBe(0);
        json.GetProperty("items").GetArrayLength().ShouldBe(0);
    }
}
