using System.Net;
using PolyBucket.Api.Features.ACL.Domain;
using Shouldly;
using Xunit;

namespace PolyBucket.Api.Tests.Features.ModelModeration.ApproveModel;

[Collection("TestCollection")]
public class ApproveModelIntegrationTests : ModelModerationIntegrationTest
{
    public ApproveModelIntegrationTests(TestCollectionFixture testFixture) : base(testFixture)
    {
    }

    [Fact(DisplayName = "When the caller is anonymous, approve returns Unauthorized.")]
    public async Task ApproveModel_Anonymous_ReturnsUnauthorized()
    {
        // Arrange
        await ResetStateAsync();
        using var client = Factory.CreateClient();

        // Act
        var response = await client.PostAsync($"/api/moderation/models/{Guid.NewGuid()}/approve", null);

        // Assert
        response.StatusCode.ShouldBe(HttpStatusCode.Unauthorized);
    }

    [Fact(DisplayName = "When the caller can view the queue but cannot approve, approve returns Forbidden.")]
    public async Task ApproveModel_ViewOnly_ReturnsForbidden()
    {
        // Arrange
        await ResetStateAsync();
        var library = await SeedLibraryAsync();
        await CreateUserWithPermissionsAsync("approve-view@test.com", PermissionConstants.MODERATION_VIEW_QUEUE);
        using var client = await AuthorizedClient("approve-view@test.com");

        // Act
        var response = await client.PostAsync($"/api/moderation/models/{library.PendingPublic.Id}/approve", null);

        // Assert
        response.StatusCode.ShouldBe(HttpStatusCode.Forbidden);
    }

    [Fact(DisplayName = "When a public model is approved, it becomes public and the audit and notice are stored.")]
    public async Task ApproveModel_PublicPending_ReturnsNoContent()
    {
        // Arrange
        await ResetStateAsync();
        var library = await SeedLibraryAsync();
        var approver = await CreateUserWithPermissionsAsync("approve-ok@test.com", PermissionConstants.MODERATION_APPROVE_MODELS);
        using var client = await AuthorizedClient(approver.Email);
        using var authorClient = await AuthorizedClient(library.Author.Email);

        // Act
        var response = await client.PostAsync($"/api/moderation/models/{library.PendingPublic.Id}/approve", null);

        // Assert
        response.StatusCode.ShouldBe(HttpStatusCode.NoContent);
        var stored = await ReloadModelAsync(library.PendingPublic.Id);
        stored.IsPublic.ShouldBeTrue();
        var catalog = await authorClient.GetAsync("/api/models?page=1&take=20");
        (await catalog.Content.ReadAsStringAsync()).ShouldContain(library.PendingPublic.Name);
        var audit = await FindAuditAsync(library.PendingPublic.Id, ModerationAction.Approve);
        audit.ShouldNotBeNull();
        audit.PerformedByUserId.ShouldBe(approver.Id);
        var notices = await FindNoticesAsync(library.Author.Id, NotificationType.ModelApproved);
        notices.Count.ShouldBe(1);
        notices[0].Message.ShouldContain(library.PendingPublic.Name);
    }

    [Fact(DisplayName = "When a private model is approved, it stays off the public list.")]
    public async Task ApproveModel_PrivatePending_StaysHidden()
    {
        // Arrange
        await ResetStateAsync();
        var library = await SeedLibraryAsync();
        await CreateUserWithPermissionsAsync("approve-private@test.com", PermissionConstants.MODERATION_APPROVE_MODELS);
        using var client = await AuthorizedClient("approve-private@test.com");
        using var authorClient = await AuthorizedClient(library.Author.Email);

        // Act
        var response = await client.PostAsync($"/api/moderation/models/{library.PendingPrivate.Id}/approve", null);

        // Assert
        response.StatusCode.ShouldBe(HttpStatusCode.NoContent);
        var stored = await ReloadModelAsync(library.PendingPrivate.Id);
        stored.IsPublic.ShouldBeFalse();
        var catalog = await authorClient.GetAsync("/api/models?page=1&take=20");
        (await catalog.Content.ReadAsStringAsync()).ShouldNotContain(library.PendingPrivate.Name);
    }

    [Fact(DisplayName = "When the model id is unknown, approve returns NotFound.")]
    public async Task ApproveModel_Missing_ReturnsNotFound()
    {
        // Arrange
        await ResetStateAsync();
        await CreateUserWithPermissionsAsync("approve-missing@test.com", PermissionConstants.MODERATION_APPROVE_MODELS);
        using var client = await AuthorizedClient("approve-missing@test.com");

        // Act
        var response = await client.PostAsync($"/api/moderation/models/{Guid.NewGuid()}/approve", null);

        // Assert
        response.StatusCode.ShouldBe(HttpStatusCode.NotFound);
    }

    [Fact(DisplayName = "When the model id is not a guid, the approve route returns NotFound.")]
    public async Task ApproveModel_MalformedId_ReturnsNotFound()
    {
        // Arrange
        await ResetStateAsync();
        await CreateUserWithPermissionsAsync("approve-bad-id@test.com", PermissionConstants.MODERATION_APPROVE_MODELS);
        using var client = await AuthorizedClient("approve-bad-id@test.com");

        // Act
        var response = await client.PostAsync("/api/moderation/models/not-a-guid/approve", null);

        // Assert
        response.StatusCode.ShouldBe(HttpStatusCode.NotFound);
    }

    [Fact(DisplayName = "When the model is already approved, approve returns Conflict.")]
    public async Task ApproveModel_AlreadyApproved_ReturnsConflict()
    {
        // Arrange
        await ResetStateAsync();
        var library = await SeedLibraryAsync();
        await CreateUserWithPermissionsAsync("approve-again@test.com", PermissionConstants.MODERATION_APPROVE_MODELS);
        using var client = await AuthorizedClient("approve-again@test.com");

        // Act
        var response = await client.PostAsync($"/api/moderation/models/{library.ApprovedByReviewer.Id}/approve", null);

        // Assert
        response.StatusCode.ShouldBe(HttpStatusCode.Conflict);
    }

    [Fact(DisplayName = "When the model is rejected, approve returns Conflict.")]
    public async Task ApproveModel_Rejected_ReturnsConflict()
    {
        // Arrange
        await ResetStateAsync();
        var library = await SeedLibraryAsync();
        await CreateUserWithPermissionsAsync("approve-rejected@test.com", PermissionConstants.MODERATION_APPROVE_MODELS);
        using var client = await AuthorizedClient("approve-rejected@test.com");

        // Act
        var response = await client.PostAsync($"/api/moderation/models/{library.Rejected.Id}/approve", null);

        // Assert
        response.StatusCode.ShouldBe(HttpStatusCode.Conflict);
    }
}
