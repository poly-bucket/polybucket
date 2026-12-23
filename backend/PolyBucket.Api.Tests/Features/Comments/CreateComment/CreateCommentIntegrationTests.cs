using System.Net;
using System.Net.Http.Json;
using PolyBucket.Api.Features.Authentication.Authorization;
using Shouldly;

namespace PolyBucket.Api.Tests.Features.Comments.CreateComment;

[Collection("TestCollection")]
public class CreateCommentIntegrationTests : CommentsIntegrationTest
{
    public CreateCommentIntegrationTests(TestCollectionFixture testFixture) : base(testFixture)
    {
    }

    [Fact(DisplayName = "When the request is unauthenticated, CreateComment returns Unauthorized.")]
    public async Task CreateComment_WithoutAuthentication_ReturnsUnauthorized()
    {
        // Arrange
        await ResetStateAsync();
        var client = Factory.CreateClient();

        // Act
        var response = await client.PostAsJsonAsync("/api/comments", new { target = new { targetId = Guid.NewGuid(), targetType = "Model" }, content = "hi" });

        // Assert
        response.StatusCode.ShouldBe(HttpStatusCode.Unauthorized);
    }

    [Fact(DisplayName = "When a verified user comments on a model, the comment is stored.")]
    public async Task CreateComment_OnModel_ReturnsOk()
    {
        // Arrange
        await ResetStateAsync();
        var author = await CreateTestUser("create-ok@test.com", Password);
        var model = await ModelFactory.CreateTestModel("Create model", "desc", author.Id);
        using var client = await AuthorizedClient(author.Email);

        // Act
        var response = await client.PostAsJsonAsync("/api/comments", CommentBody(model.Id, "Printed well"));

        // Assert
        response.StatusCode.ShouldBe(HttpStatusCode.OK);
        var id = (await ReadBody(response)).GetProperty("id").GetGuid();
        (await FindCommentAsync(id))!.Content.ShouldBe("Printed well");
    }

    [Fact(DisplayName = "When the model does not exist, CreateComment returns NotFound.")]
    public async Task CreateComment_UnknownModel_ReturnsNotFound()
    {
        // Arrange
        await ResetStateAsync();
        using var client = await ClientFor("create-missing-model@test.com", "User");

        // Act
        var response = await client.PostAsJsonAsync("/api/comments", CommentBody(Guid.NewGuid(), "hello"));

        // Assert
        response.StatusCode.ShouldBe(HttpStatusCode.NotFound);
    }

    [Fact(DisplayName = "When the content is blank, CreateComment returns BadRequest.")]
    public async Task CreateComment_BlankContent_ReturnsBadRequest()
    {
        // Arrange
        await ResetStateAsync();
        var author = await CreateTestUser("create-blank@test.com", Password);
        var model = await ModelFactory.CreateTestModel("Blank model", "desc", author.Id);
        using var client = await AuthorizedClient(author.Email);

        // Act
        var response = await client.PostAsJsonAsync("/api/comments", CommentBody(model.Id, ""));

        // Assert
        response.StatusCode.ShouldBe(HttpStatusCode.BadRequest);
    }

    [Fact(DisplayName = "When the content is longer than 2000 characters, CreateComment returns BadRequest.")]
    public async Task CreateComment_ContentTooLong_ReturnsBadRequest()
    {
        // Arrange
        await ResetStateAsync();
        var author = await CreateTestUser("create-long@test.com", Password);
        var model = await ModelFactory.CreateTestModel("Long model", "desc", author.Id);
        using var client = await AuthorizedClient(author.Email);

        // Act
        var response = await client.PostAsJsonAsync("/api/comments", CommentBody(model.Id, new string('a', CommentLimits.MaxContentLength + 1)));

        // Assert
        response.StatusCode.ShouldBe(HttpStatusCode.BadRequest);
    }

    [Fact(DisplayName = "When the parent comment does not exist, CreateComment returns BadRequest.")]
    public async Task CreateComment_MissingParent_ReturnsBadRequest()
    {
        // Arrange
        await ResetStateAsync();
        var author = await CreateTestUser("create-parent@test.com", Password);
        var model = await ModelFactory.CreateTestModel("Parent model", "desc", author.Id);
        using var client = await AuthorizedClient(author.Email);

        // Act
        var response = await client.PostAsJsonAsync("/api/comments", CommentBody(model.Id, "reply", Guid.NewGuid()));

        // Assert
        response.StatusCode.ShouldBe(HttpStatusCode.BadRequest);
        (await ReadBody(response)).GetProperty("message").GetString().ShouldBe("Parent comment not found");
    }

    [Fact(DisplayName = "When the parent comment belongs to another target, CreateComment returns BadRequest.")]
    public async Task CreateComment_ParentOnOtherTarget_ReturnsBadRequest()
    {
        // Arrange
        await ResetStateAsync();
        var seeded = await SeedCommentAsync("create-other-target@test.com");
        var other = await ModelFactory.CreateTestModel("Other model", "desc", seeded.Author.Id);
        using var client = await AuthorizedClient(seeded.Author.Email);

        // Act
        var response = await client.PostAsJsonAsync("/api/comments", CommentBody(other.Id, "reply", seeded.Comment.Id));

        // Assert
        response.StatusCode.ShouldBe(HttpStatusCode.BadRequest);
        (await ReadBody(response)).GetProperty("message").GetString().ShouldBe("Parent comment is not for the same target");
    }

    [Fact(DisplayName = "When a reply targets another reply, it is stored under the top-level comment.")]
    public async Task CreateComment_ReplyToReply_UsesTopLevelParent()
    {
        // Arrange
        await ResetStateAsync();
        var author = await CreateTestUser("create-nested@test.com", Password);
        var model = await ModelFactory.CreateTestModel("Nested model", "desc", author.Id);
        using var client = await AuthorizedClient(author.Email);
        var top = await client.PostAsJsonAsync("/api/comments", CommentBody(model.Id, "top"));
        var topId = (await ReadBody(top)).GetProperty("id").GetGuid();
        var reply = await client.PostAsJsonAsync("/api/comments", CommentBody(model.Id, "reply", topId));
        var replyId = (await ReadBody(reply)).GetProperty("id").GetGuid();

        // Act
        var nested = await client.PostAsJsonAsync("/api/comments", CommentBody(model.Id, "nested", replyId));

        // Assert
        nested.StatusCode.ShouldBe(HttpStatusCode.OK);
        var nestedId = (await ReadBody(nested)).GetProperty("id").GetGuid();
        (await FindCommentAsync(nestedId))!.ParentCommentId.ShouldBe(topId);
    }

    [Fact(DisplayName = "When a comment mentions another user, that user is notified once and the author is not.")]
    public async Task CreateComment_Mention_NotifiesOtherUserOnce()
    {
        // Arrange
        await ResetStateAsync();
        var author = await CreateTestUser("create-mention-author@test.com", Password);
        var mentioned = await CreateTestUser("create-mention-user@test.com", Password);
        var model = await ModelFactory.CreateTestModel("Mention model", "desc", author.Id);
        using var client = await AuthorizedClient(author.Email);

        // Act
        var response = await client.PostAsJsonAsync("/api/comments", CommentBody(model.Id, $"Thanks @{mentioned.Username} for the tip"));

        // Assert
        response.StatusCode.ShouldBe(HttpStatusCode.OK);
        (await CountNotificationsAsync(mentioned.Id, NotificationType.UserMentioned)).ShouldBe(1);
        (await CountNotificationsAsync(author.Id, NotificationType.UserMentioned)).ShouldBe(0);
    }

    [Fact(DisplayName = "When two usernames collide by case and a comment mentions one, the comment is stored and no mention notifications are sent.")]
    public async Task CreateComment_AmbiguousMentionCaseCollision_SucceedsWithoutMentionNotifications()
    {
        // Arrange
        await ResetStateAsync();
        var author = await CreateTestUser("create-collision-author@test.com", Password);
        var upper = await CreateUserWithUsername("create-collision-upper@test.com", "Cody");
        var lower = await CreateUserWithUsername("create-collision-lower@test.com", "cody");
        var model = await ModelFactory.CreateTestModel("Collision model", "desc", author.Id);
        using var client = await AuthorizedClient(author.Email);

        // Act
        var response = await client.PostAsJsonAsync("/api/comments", CommentBody(model.Id, "Ping @cody"));

        // Assert
        response.StatusCode.ShouldBe(HttpStatusCode.OK);
        var id = (await ReadBody(response)).GetProperty("id").GetGuid();
        (await FindCommentAsync(id))!.Content.ShouldBe("Ping @cody");
        (await CountNotificationsAsync(upper.Id, NotificationType.UserMentioned)).ShouldBe(0);
        (await CountNotificationsAsync(lower.Id, NotificationType.UserMentioned)).ShouldBe(0);
    }

    [Fact(DisplayName = "When case-colliding usernames exist, mentioning a unique user still succeeds and notifies that user.")]
    public async Task CreateComment_MentionUniqueUserDespiteCollision_NotifiesTarget()
    {
        // Arrange
        await ResetStateAsync();
        var author = await CreateTestUser("create-collision-alice-author@test.com", Password);
        await CreateUserWithUsername("create-collision-alice-upper@test.com", "Cody");
        await CreateUserWithUsername("create-collision-alice-lower@test.com", "cody");
        var alice = await CreateUserWithUsername("create-collision-alice@test.com", "alice");
        var model = await ModelFactory.CreateTestModel("Collision alice model", "desc", author.Id);
        using var client = await AuthorizedClient(author.Email);

        // Act
        var response = await client.PostAsJsonAsync("/api/comments", CommentBody(model.Id, "Hi @alice"));

        // Assert
        response.StatusCode.ShouldBe(HttpStatusCode.OK);
        (await CountNotificationsAsync(alice.Id, NotificationType.UserMentioned)).ShouldBe(1);
    }

    [Fact(DisplayName = "When only one user matches a mention case-insensitively, that user is notified.")]
    public async Task CreateComment_CaseInsensitiveUniqueMention_NotifiesUser()
    {
        // Arrange
        await ResetStateAsync();
        var author = await CreateTestUser("create-case-mention-author@test.com", Password);
        var cody = await CreateUserWithUsername("create-case-mention-cody@test.com", "Cody");
        var model = await ModelFactory.CreateTestModel("Case mention model", "desc", author.Id);
        using var client = await AuthorizedClient(author.Email);

        // Act
        var response = await client.PostAsJsonAsync("/api/comments", CommentBody(model.Id, "Thanks @cody"));

        // Assert
        response.StatusCode.ShouldBe(HttpStatusCode.OK);
        (await CountNotificationsAsync(cody.Id, NotificationType.UserMentioned)).ShouldBe(1);
    }

    [Fact(DisplayName = "When a soft-deleted user shares a case-insensitive name, the active user is notified.")]
    public async Task CreateComment_MentionSkipsSoftDeletedCaseVariant_NotifiesActiveUser()
    {
        // Arrange
        await ResetStateAsync();
        var author = await CreateTestUser("create-deleted-collision-author@test.com", Password);
        await CreateUserWithUsername("create-deleted-collision-lower@test.com", "cody", DateTime.UtcNow);
        var cody = await CreateUserWithUsername("create-deleted-collision-upper@test.com", "Cody");
        var model = await ModelFactory.CreateTestModel("Deleted collision model", "desc", author.Id);
        using var client = await AuthorizedClient(author.Email);

        // Act
        var response = await client.PostAsJsonAsync("/api/comments", CommentBody(model.Id, "Thanks @cody"));

        // Assert
        response.StatusCode.ShouldBe(HttpStatusCode.OK);
        (await CountNotificationsAsync(cody.Id, NotificationType.UserMentioned)).ShouldBe(1);
    }

    [Fact(DisplayName = "When email verification is required and the caller is unverified, CreateComment returns Forbidden.")]
    public async Task CreateComment_UnverifiedEmail_ReturnsForbidden()
    {
        // Arrange
        await ResetStateAsync();
        await RequireEmailVerificationAsync();
        var author = await CreateTestUser("create-unverified@test.com", Password);
        var model = await ModelFactory.CreateTestModel("Unverified model", "desc", author.Id);
        using var client = await UnverifiedClient(author);

        // Act
        var response = await client.PostAsJsonAsync("/api/comments", CommentBody(model.Id, "hello"));

        // Assert
        response.StatusCode.ShouldBe(HttpStatusCode.Forbidden);
        (await response.Content.ReadAsStringAsync()).ShouldContain(RequireVerifiedEmailAttribute.ErrorCode);
    }

    [Fact(DisplayName = "When the target type is Report, CreateComment returns BadRequest.")]
    public async Task CreateComment_ReportTarget_ReturnsBadRequest()
    {
        // Arrange
        await ResetStateAsync();
        using var client = await ClientFor("create-report-target@test.com", "User");

        // Act
        var response = await client.PostAsJsonAsync("/api/comments", CommentBody(Guid.NewGuid(), "hello", targetType: "Report"));

        // Assert
        response.StatusCode.ShouldBe(HttpStatusCode.BadRequest);
        (await ReadBody(response)).GetProperty("message").GetString().ShouldContain("not supported");
    }
}
