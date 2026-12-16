using System.Net;
using System.Net.Http.Json;
using PolyBucket.Api.Features.ACL.Domain;
using Shouldly;
using Xunit;

namespace PolyBucket.Api.Tests.Features.ModelModeration.EditModeratorModel;

[Collection("TestCollection")]
public class EditModeratorModelIntegrationTests : ModelModerationIntegrationTest
{
    public EditModeratorModelIntegrationTests(TestCollectionFixture testFixture) : base(testFixture)
    {
    }

    [Fact(DisplayName = "When the caller is anonymous, edit returns Unauthorized.")]
    public async Task EditModeratorModel_Anonymous_ReturnsUnauthorized()
    {
        // Arrange
        await ResetStateAsync();
        using var client = Factory.CreateClient();

        // Act
        var response = await client.PutAsJsonAsync($"/api/moderation/models/{Guid.NewGuid()}", EditBody());

        // Assert
        response.StatusCode.ShouldBe(HttpStatusCode.Unauthorized);
    }

    [Fact(DisplayName = "When the caller cannot edit models, edit returns Forbidden.")]
    public async Task EditModeratorModel_WithoutEditPermission_ReturnsForbidden()
    {
        // Arrange
        await ResetStateAsync();
        var library = await SeedLibraryAsync();
        await CreateUserWithPermissionsAsync("edit-view@test.com", PermissionConstants.MODERATION_VIEW_QUEUE);
        using var client = await AuthorizedClient("edit-view@test.com");

        // Act
        var response = await client.PutAsJsonAsync($"/api/moderation/models/{library.PendingPublic.Id}", EditBody());

        // Assert
        response.StatusCode.ShouldBe(HttpStatusCode.Forbidden);
    }

    [Fact(DisplayName = "When the edit is valid, the name is stored, empty tags stay, and the audit row records both names.")]
    public async Task EditModeratorModel_Valid_ReturnsOk()
    {
        // Arrange
        await ResetStateAsync();
        var author = await CreateTestUser("edit-author@test.com", Password);
        var model = new Model
        {
            Id = Guid.NewGuid(),
            Name = "Old bench title",
            Description = "Original description long enough",
            License = LicenseTypes.MIT,
            Privacy = PrivacySettings.Public,
            AuthorId = author.Id,
            CreatedAt = DateTime.UtcNow,
            UpdatedAt = DateTime.UtcNow
        };
        model.Tags.Add(new Tag { Id = Guid.NewGuid(), Name = "keep-me", Color = "#fff" });
        DbContext.Models.Add(model);
        await DbContext.SaveChangesAsync();
        var editor = await CreateUserWithPermissionsAsync("edit-ok@test.com", PermissionConstants.MODERATION_EDIT_MODELS);
        using var client = await AuthorizedClient(editor.Email);

        // Act
        var response = await client.PutAsJsonAsync($"/api/moderation/models/{model.Id}", EditBody());

        // Assert
        response.StatusCode.ShouldBe(HttpStatusCode.OK);
        var stored = await ReloadModelAsync(model.Id);
        stored.Name.ShouldBe("Updated benchy name");
        stored.Tags.ShouldContain(tag => tag.Name == "keep-me");
        var audit = await FindAuditAsync(model.Id, ModerationAction.Edit);
        audit.ShouldNotBeNull();
        audit.PerformedByUserId.ShouldBe(editor.Id);
        audit.PreviousValues.ShouldNotBeNull();
        audit.PreviousValues.ShouldContain("Old bench title");
        audit.NewValues.ShouldNotBeNull();
        audit.NewValues.ShouldContain("Updated benchy name");
    }

    [Fact(DisplayName = "When the name is too short, edit returns BadRequest.")]
    public async Task EditModeratorModel_ShortName_ReturnsBadRequest()
    {
        // Arrange
        await ResetStateAsync();
        var library = await SeedLibraryAsync();
        await CreateUserWithPermissionsAsync("edit-short-name@test.com", PermissionConstants.MODERATION_EDIT_MODELS);
        using var client = await AuthorizedClient("edit-short-name@test.com");

        // Act
        var response = await client.PutAsJsonAsync(
            $"/api/moderation/models/{library.PendingPublic.Id}",
            EditBody(name: "No"));

        // Assert
        response.StatusCode.ShouldBe(HttpStatusCode.BadRequest);
    }

    [Fact(DisplayName = "When the description is too short, edit returns BadRequest.")]
    public async Task EditModeratorModel_ShortDescription_ReturnsBadRequest()
    {
        // Arrange
        await ResetStateAsync();
        var library = await SeedLibraryAsync();
        await CreateUserWithPermissionsAsync("edit-short-desc@test.com", PermissionConstants.MODERATION_EDIT_MODELS);
        using var client = await AuthorizedClient("edit-short-desc@test.com");

        // Act
        var response = await client.PutAsJsonAsync(
            $"/api/moderation/models/{library.PendingPublic.Id}",
            EditBody(description: "too short"));

        // Assert
        response.StatusCode.ShouldBe(HttpStatusCode.BadRequest);
    }

    [Fact(DisplayName = "When the model id is unknown, edit returns NotFound.")]
    public async Task EditModeratorModel_Missing_ReturnsNotFound()
    {
        // Arrange
        await ResetStateAsync();
        await CreateUserWithPermissionsAsync("edit-missing@test.com", PermissionConstants.MODERATION_EDIT_MODELS);
        using var client = await AuthorizedClient("edit-missing@test.com");

        // Act
        var response = await client.PutAsJsonAsync($"/api/moderation/models/{Guid.NewGuid()}", EditBody());

        // Assert
        response.StatusCode.ShouldBe(HttpStatusCode.NotFound);
    }

    private static object EditBody(
        string name = "Updated benchy name",
        string description = "Updated description with enough length") => new
    {
        name,
        description,
        privacy = "Public",
        action = "Edit",
        tags = Array.Empty<string>(),
        categories = Array.Empty<string>(),
        moderationNotes = "fixed the title"
    };
}
