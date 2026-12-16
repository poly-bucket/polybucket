using System.Net;
using Shouldly;

namespace PolyBucket.Api.Tests.Features.Notifications.MarkNotificationRead;

[Collection("TestCollection")]
public class MarkNotificationReadIntegrationTests : NotificationHostTest
{
    public MarkNotificationReadIntegrationTests(TestCollectionFixture testFixture) : base(testFixture)
    {
    }

    [Fact(DisplayName = "When the caller is anonymous, marking one notification read returns Unauthorized.")]
    public async Task MarkRead_Anonymous_Returns401()
    {
        // Arrange
        await ResetStateAsync();
        using var client = Factory.CreateClient();

        // Act
        var response = await client.PostAsync($"/api/notifications/{Guid.NewGuid()}/read", null);

        // Assert
        response.StatusCode.ShouldBe(HttpStatusCode.Unauthorized);
    }

    [Fact(DisplayName = "When the notification id is not a guid, the route does not match and returns Not Found.")]
    public async Task MarkRead_MalformedId_Returns404()
    {
        // Arrange
        await ResetStateAsync();
        var user = await CreateVerifiedUserAsync("mark-bad-id@polybucket.test");
        using var client = await ClientForAsync(user.Email);

        // Act
        var response = await client.PostAsync("/api/notifications/not-a-guid/read", null);

        // Assert
        response.StatusCode.ShouldBe(HttpStatusCode.NotFound);
    }

    [Fact(DisplayName = "When the notification id is unknown, marking it read returns Not Found.")]
    public async Task MarkRead_Unknown_Returns404()
    {
        // Arrange
        await ResetStateAsync();
        var user = await CreateVerifiedUserAsync("mark-missing@polybucket.test");
        using var client = await ClientForAsync(user.Email);

        // Act
        var response = await client.PostAsync($"/api/notifications/{Guid.NewGuid()}/read", null);

        // Assert
        response.StatusCode.ShouldBe(HttpStatusCode.NotFound);
    }

    [Fact(DisplayName = "When the notification belongs to someone else, marking it read returns Not Found and leaves it unread.")]
    public async Task MarkRead_OtherUser_Returns404()
    {
        // Arrange
        await ResetStateAsync();
        var owner = await CreateVerifiedUserAsync("mark-owner@polybucket.test");
        var intruder = await CreateVerifiedUserAsync("mark-intruder@polybucket.test");
        var row = NotificationTestData.Add(
            DbContext, owner.Id, "Owned", new DateTime(2026, 1, 1, 0, 0, 0, DateTimeKind.Utc));
        await SaveNotificationsAsync();
        using var client = await ClientForAsync(intruder.Email);

        // Act
        var response = await client.PostAsync($"/api/notifications/{row.Id}/read", null);

        // Assert
        response.StatusCode.ShouldBe(HttpStatusCode.NotFound);
        var stored = await ReloadAsync(row.Id);
        stored.IsRead.ShouldBeFalse();
        stored.ReadAt.ShouldBeNull();
    }

    [Fact(DisplayName = "When the notification is deleted, marking it read returns Not Found.")]
    public async Task MarkRead_Deleted_Returns404()
    {
        // Arrange
        await ResetStateAsync();
        var user = await CreateVerifiedUserAsync("mark-deleted@polybucket.test");
        var row = NotificationTestData.Add(
            DbContext,
            user.Id,
            "Deleted",
            new DateTime(2026, 1, 2, 0, 0, 0, DateTimeKind.Utc),
            deletedAt: DateTime.UtcNow);
        await SaveNotificationsAsync();
        using var client = await ClientForAsync(user.Email);

        // Act
        var response = await client.PostAsync($"/api/notifications/{row.Id}/read", null);

        // Assert
        response.StatusCode.ShouldBe(HttpStatusCode.NotFound);
        (await ReloadAsync(row.Id)).IsRead.ShouldBeFalse();
    }

    [Fact(DisplayName = "When the notification is already read, marking it read returns No Content and keeps ReadAt.")]
    public async Task MarkRead_AlreadyRead_KeepsReadAt()
    {
        // Arrange
        await ResetStateAsync();
        var user = await CreateVerifiedUserAsync("mark-already@polybucket.test");
        var readAt = new DateTime(2026, 2, 3, 4, 5, 6, DateTimeKind.Utc);
        var row = NotificationTestData.Add(
            DbContext,
            user.Id,
            "Read",
            new DateTime(2026, 2, 1, 0, 0, 0, DateTimeKind.Utc),
            isRead: true,
            readAt: readAt);
        await SaveNotificationsAsync();
        using var client = await ClientForAsync(user.Email);

        // Act
        var response = await client.PostAsync($"/api/notifications/{row.Id}/read", null);

        // Assert
        response.StatusCode.ShouldBe(HttpStatusCode.NoContent);
        var stored = await ReloadAsync(row.Id);
        stored.IsRead.ShouldBeTrue();
        stored.ReadAt.ShouldBe(readAt);
    }

    [Fact(DisplayName = "Marking an unread notification read returns No Content and leaves a second row unread.")]
    public async Task MarkRead_Unread_MarksOnlyThatRow()
    {
        // Arrange
        await ResetStateAsync();
        var user = await CreateVerifiedUserAsync("mark-one@polybucket.test");
        var first = NotificationTestData.Add(
            DbContext, user.Id, "First", new DateTime(2026, 3, 1, 0, 0, 0, DateTimeKind.Utc));
        var second = NotificationTestData.Add(
            DbContext, user.Id, "Second", new DateTime(2026, 3, 2, 0, 0, 0, DateTimeKind.Utc));
        await SaveNotificationsAsync();
        using var client = await ClientForAsync(user.Email);

        // Act
        var response = await client.PostAsync($"/api/notifications/{first.Id}/read", null);

        // Assert
        response.StatusCode.ShouldBe(HttpStatusCode.NoContent);
        var marked = await ReloadAsync(first.Id);
        marked.IsRead.ShouldBeTrue();
        marked.ReadAt.ShouldNotBeNull();
        var untouched = await ReloadAsync(second.Id);
        untouched.IsRead.ShouldBeFalse();
        untouched.ReadAt.ShouldBeNull();
    }

    [Fact(DisplayName = "An expired unread notification can still be marked read.")]
    public async Task MarkRead_Expired_Returns204()
    {
        // Arrange
        await ResetStateAsync();
        var user = await CreateVerifiedUserAsync("mark-expired@polybucket.test");
        var row = NotificationTestData.Add(
            DbContext,
            user.Id,
            "Expired",
            new DateTime(2026, 3, 3, 0, 0, 0, DateTimeKind.Utc),
            expiresAt: DateTime.UtcNow.AddMinutes(-5));
        await SaveNotificationsAsync();
        using var client = await ClientForAsync(user.Email);

        // Act
        var response = await client.PostAsync($"/api/notifications/{row.Id}/read", null);

        // Assert
        response.StatusCode.ShouldBe(HttpStatusCode.NoContent);
        var stored = await ReloadAsync(row.Id);
        stored.IsRead.ShouldBeTrue();
        stored.ReadAt.ShouldNotBeNull();
    }
}
