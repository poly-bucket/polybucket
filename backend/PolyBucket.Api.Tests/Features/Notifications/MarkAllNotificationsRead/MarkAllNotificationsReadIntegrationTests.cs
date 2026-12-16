using System.Net;
using Shouldly;

namespace PolyBucket.Api.Tests.Features.Notifications.MarkAllNotificationsRead;

[Collection("TestCollection")]
public class MarkAllNotificationsReadIntegrationTests : NotificationHostTest
{
    public MarkAllNotificationsReadIntegrationTests(TestCollectionFixture testFixture) : base(testFixture)
    {
    }

    [Fact(DisplayName = "When the caller is anonymous, marking all notifications read returns Unauthorized.")]
    public async Task MarkAll_Anonymous_Returns401()
    {
        // Arrange
        await ResetStateAsync();
        using var client = Factory.CreateClient();

        // Act
        var response = await client.PostAsync("/api/notifications/read-all", null);

        // Assert
        response.StatusCode.ShouldBe(HttpStatusCode.Unauthorized);
    }

    [Fact(DisplayName = "When the user has no unread rows, marking all read returns zero and keeps ReadAt.")]
    public async Task MarkAll_NoneUnread_ReturnsZero()
    {
        // Arrange
        await ResetStateAsync();
        var user = await CreateVerifiedUserAsync("mark-all-zero@polybucket.test");
        var readAt = new DateTime(2026, 4, 1, 2, 3, 4, DateTimeKind.Utc);
        var row = NotificationTestData.Add(
            DbContext,
            user.Id,
            "Read",
            new DateTime(2026, 4, 1, 0, 0, 0, DateTimeKind.Utc),
            isRead: true,
            readAt: readAt);
        await SaveNotificationsAsync();
        using var client = await ClientForAsync(user.Email);

        // Act
        var response = await client.PostAsync("/api/notifications/read-all", null);

        // Assert
        response.StatusCode.ShouldBe(HttpStatusCode.OK);
        (await ReadJsonAsync(response)).GetProperty("updated").GetInt32().ShouldBe(0);
        (await ReloadAsync(row.Id)).ReadAt.ShouldBe(readAt);
    }

    [Fact(DisplayName = "Marking all read updates the caller's unread rows, including expired rows, and leaves other rows unchanged.")]
    public async Task MarkAll_UnreadRows_UpdatesOnlyThoseRows()
    {
        // Arrange
        await ResetStateAsync();
        var user = await CreateVerifiedUserAsync("mark-all-owner@polybucket.test");
        var other = await CreateVerifiedUserAsync("mark-all-other@polybucket.test");
        var now = DateTime.UtcNow;
        var keptReadAt = new DateTime(2026, 5, 1, 0, 0, 0, DateTimeKind.Utc);
        var open = NotificationTestData.Add(DbContext, user.Id, "Open", now.AddMinutes(-10));
        var expired = NotificationTestData.Add(
            DbContext, user.Id, "Expired", now.AddMinutes(-9), expiresAt: now.AddMinutes(-1));
        var already = NotificationTestData.Add(
            DbContext, user.Id, "Read", now.AddMinutes(-8), isRead: true, readAt: keptReadAt);
        var deleted = NotificationTestData.Add(
            DbContext, user.Id, "Deleted", now.AddMinutes(-7), deletedAt: now);
        var foreign = NotificationTestData.Add(DbContext, other.Id, "Foreign", now.AddMinutes(-6));
        await SaveNotificationsAsync();
        using var client = await ClientForAsync(user.Email);

        // Act
        var response = await client.PostAsync("/api/notifications/read-all", null);

        // Assert
        response.StatusCode.ShouldBe(HttpStatusCode.OK);
        (await ReadJsonAsync(response)).GetProperty("updated").GetInt32().ShouldBe(2);
        (await ReloadAsync(open.Id)).IsRead.ShouldBeTrue();
        (await ReloadAsync(open.Id)).ReadAt.ShouldNotBeNull();
        (await ReloadAsync(expired.Id)).IsRead.ShouldBeTrue();
        (await ReloadAsync(expired.Id)).ReadAt.ShouldNotBeNull();
        var kept = await ReloadAsync(already.Id);
        kept.IsRead.ShouldBeTrue();
        kept.ReadAt.ShouldBe(keptReadAt);
        (await ReloadAsync(deleted.Id)).IsRead.ShouldBeFalse();
        (await ReloadAsync(foreign.Id)).IsRead.ShouldBeFalse();
    }
}
