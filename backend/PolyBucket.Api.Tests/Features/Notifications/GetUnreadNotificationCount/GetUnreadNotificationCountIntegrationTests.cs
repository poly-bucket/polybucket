using System.Net;
using PolyBucket.Api.Middleware;
using Shouldly;

namespace PolyBucket.Api.Tests.Features.Notifications.GetUnreadNotificationCount;

[Collection("TestCollection")]
public class GetUnreadNotificationCountIntegrationTests : NotificationHostTest
{
    public GetUnreadNotificationCountIntegrationTests(TestCollectionFixture testFixture) : base(testFixture)
    {
    }

    [Fact(DisplayName = "When the caller is anonymous, GET unread count returns Unauthorized.")]
    public async Task GetUnreadCount_Anonymous_Returns401()
    {
        // Arrange
        await ResetStateAsync();
        using var client = Factory.CreateClient();

        // Act
        var response = await client.GetAsync("/api/notifications/unread-count");

        // Assert
        response.StatusCode.ShouldBe(HttpStatusCode.Unauthorized);
    }

    [Fact(DisplayName = "When the site is private, an anonymous GET unread count returns Unauthorized with the site access marker.")]
    public async Task GetUnreadCount_PrivateSiteAnonymous_Returns401WithMarker()
    {
        // Arrange
        await ResetStateAsync();
        await SetPrivateSiteAsync();
        using var client = Factory.CreateClient();

        // Act
        var response = await client.GetAsync("/api/notifications/unread-count");

        // Assert
        response.StatusCode.ShouldBe(HttpStatusCode.Unauthorized);
        response.Headers.GetValues(PrivateSiteAccessMiddleware.MarkerHeader).Single()
            .ShouldBe(PrivateSiteAccessMiddleware.MarkerValue);
    }

    [Fact(DisplayName = "When the user has no unread rows, the unread count is 0 and the response is not stored.")]
    public async Task GetUnreadCount_NoneUnread_ReturnsZeroAndNoStore()
    {
        // Arrange
        await ResetStateAsync();
        var user = await CreateVerifiedUserAsync("unread-zero@polybucket.test");
        NotificationTestData.Add(
            DbContext,
            user.Id,
            "Read",
            new DateTime(2026, 1, 1, 0, 0, 0, DateTimeKind.Utc),
            isRead: true,
            readAt: new DateTime(2026, 1, 2, 0, 0, 0, DateTimeKind.Utc));
        await SaveNotificationsAsync();
        using var client = await ClientForAsync(user.Email);

        // Act
        var response = await client.GetAsync("/api/notifications/unread-count");

        // Assert
        response.StatusCode.ShouldBe(HttpStatusCode.OK);
        (await ReadJsonAsync(response)).GetProperty("count").GetInt32().ShouldBe(0);
        AssertNoStore(response);
    }

    [Fact(DisplayName = "The unread count skips read, deleted, expired, and other users' rows, and counts a row that expires later.")]
    public async Task GetUnreadCount_Visibility_CountsOnlyVisibleUnread()
    {
        // Arrange
        await ResetStateAsync();
        var user = await CreateVerifiedUserAsync("unread-visible@polybucket.test");
        var other = await CreateVerifiedUserAsync("unread-other@polybucket.test");
        var now = DateTime.UtcNow;
        NotificationTestData.Add(DbContext, user.Id, "Open", now.AddMinutes(-10));
        NotificationTestData.Add(DbContext, user.Id, "Later", now.AddMinutes(-9), expiresAt: now.AddHours(2));
        NotificationTestData.Add(
            DbContext, user.Id, "Read", now.AddMinutes(-8), isRead: true, readAt: now.AddMinutes(-7));
        NotificationTestData.Add(DbContext, user.Id, "Deleted", now.AddMinutes(-6), deletedAt: now);
        NotificationTestData.Add(DbContext, user.Id, "Expired", now.AddMinutes(-5), expiresAt: now.AddMinutes(-1));
        NotificationTestData.Add(DbContext, other.Id, "Other", now.AddMinutes(-4));
        await SaveNotificationsAsync();
        using var client = await ClientForAsync(user.Email);

        // Act
        var response = await client.GetAsync("/api/notifications/unread-count");

        // Assert
        response.StatusCode.ShouldBe(HttpStatusCode.OK);
        (await ReadJsonAsync(response)).GetProperty("count").GetInt32().ShouldBe(2);
        AssertNoStore(response);
    }

    [Fact(DisplayName = "A type query counts only unread notifications of that type.")]
    public async Task GetUnreadCount_TypeFilter_CountsThatType()
    {
        // Arrange
        await ResetStateAsync();
        var user = await CreateVerifiedUserAsync("unread-type@polybucket.test");
        var now = DateTime.UtcNow;
        NotificationTestData.Add(
            DbContext, user.Id, "Like", now.AddMinutes(-3), type: NotificationType.ModelLiked);
        NotificationTestData.Add(
            DbContext, user.Id, "Approved", now.AddMinutes(-2), type: NotificationType.ModelApproved);
        NotificationTestData.Add(
            DbContext,
            user.Id,
            "Read like",
            now.AddMinutes(-1),
            isRead: true,
            readAt: now,
            type: NotificationType.ModelLiked);
        await SaveNotificationsAsync();
        using var client = await ClientForAsync(user.Email);

        // Act
        var response = await client.GetAsync("/api/notifications/unread-count?type=ModelLiked");

        // Assert
        response.StatusCode.ShouldBe(HttpStatusCode.OK);
        (await ReadJsonAsync(response)).GetProperty("count").GetInt32().ShouldBe(1);
        AssertNoStore(response);
    }

    [Fact(DisplayName = "An unknown type value returns Bad Request.")]
    public async Task GetUnreadCount_UnknownType_Returns400()
    {
        // Arrange
        await ResetStateAsync();
        var user = await CreateVerifiedUserAsync("unread-bad-type@polybucket.test");
        using var client = await ClientForAsync(user.Email);

        // Act
        var response = await client.GetAsync("/api/notifications/unread-count?type=NotAType");

        // Assert
        response.StatusCode.ShouldBe(HttpStatusCode.BadRequest);
    }

    private static void AssertNoStore(HttpResponseMessage response)
    {
        var cache = response.Headers.CacheControl;
        cache.ShouldNotBeNull();
        cache.NoStore.ShouldBeTrue();
    }
}
