using System.Net;
using System.Text.Json;
using PolyBucket.Api.Middleware;
using Shouldly;

namespace PolyBucket.Api.Tests.Features.Notifications.GetNotifications;

[Collection("TestCollection")]
public class GetNotificationsIntegrationTests : NotificationHostTest
{
    public GetNotificationsIntegrationTests(TestCollectionFixture testFixture) : base(testFixture)
    {
    }

    [Fact(DisplayName = "When the caller is anonymous, GET notifications returns Unauthorized.")]
    public async Task GetNotifications_Anonymous_Returns401()
    {
        // Arrange
        await ResetStateAsync();
        using var client = Factory.CreateClient();

        // Act
        var response = await client.GetAsync("/api/notifications");

        // Assert
        response.StatusCode.ShouldBe(HttpStatusCode.Unauthorized);
    }

    [Fact(DisplayName = "When the bearer token is invalid, GET notifications returns Unauthorized.")]
    public async Task GetNotifications_InvalidBearer_Returns401()
    {
        // Arrange
        await ResetStateAsync();
        using var client = InvalidBearerClient();

        // Act
        var response = await client.GetAsync("/api/notifications");

        // Assert
        response.StatusCode.ShouldBe(HttpStatusCode.Unauthorized);
    }

    [Fact(DisplayName = "When the site is private, an anonymous GET notifications returns Unauthorized with the site access marker.")]
    public async Task GetNotifications_PrivateSiteAnonymous_Returns401WithMarker()
    {
        // Arrange
        await ResetStateAsync();
        await SetPrivateSiteAsync();
        using var client = Factory.CreateClient();

        // Act
        var response = await client.GetAsync("/api/notifications");

        // Assert
        response.StatusCode.ShouldBe(HttpStatusCode.Unauthorized);
        response.Headers.GetValues(PrivateSiteAccessMiddleware.MarkerHeader).Single()
            .ShouldBe(PrivateSiteAccessMiddleware.MarkerValue);
    }

    [Fact(DisplayName = "When the signed-in user has no notifications, GET returns an empty page and zero counts.")]
    public async Task GetNotifications_Empty_ReturnsZeros()
    {
        // Arrange
        await ResetStateAsync();
        var user = await CreateVerifiedUserAsync("notifications-empty@polybucket.test");
        using var client = await ClientForAsync(user.Email);

        // Act
        var response = await client.GetAsync("/api/notifications");

        // Assert
        response.StatusCode.ShouldBe(HttpStatusCode.OK);
        var body = await ReadJsonAsync(response);
        body.GetProperty("items").GetArrayLength().ShouldBe(0);
        body.GetProperty("totalCount").GetInt32().ShouldBe(0);
        body.GetProperty("unreadCount").GetInt32().ShouldBe(0);
        body.GetProperty("totalPages").GetInt32().ShouldBe(0);
    }

    [Fact(DisplayName = "GET notifications omits another user's rows, deleted rows, and expired rows, and includes a row that expires later.")]
    public async Task GetNotifications_Visibility_OmitsHiddenRows()
    {
        // Arrange
        await ResetStateAsync();
        var user = await CreateVerifiedUserAsync("notifications-visible@polybucket.test");
        var other = await CreateVerifiedUserAsync("notifications-other@polybucket.test");
        var now = DateTime.UtcNow;
        NotificationTestData.Add(DbContext, user.Id, "Open", now.AddMinutes(-10));
        NotificationTestData.Add(DbContext, user.Id, "Later", now.AddMinutes(-5), expiresAt: now.AddHours(2));
        NotificationTestData.Add(DbContext, user.Id, "Expired", now.AddMinutes(-4), expiresAt: now.AddMinutes(-1));
        NotificationTestData.Add(DbContext, user.Id, "Deleted", now.AddMinutes(-3), deletedAt: now);
        NotificationTestData.Add(DbContext, other.Id, "Other", now.AddMinutes(-2));
        await SaveNotificationsAsync();
        using var client = await ClientForAsync(user.Email);

        // Act
        var response = await client.GetAsync("/api/notifications");

        // Assert
        response.StatusCode.ShouldBe(HttpStatusCode.OK);
        var titles = Titles(await ReadJsonAsync(response));
        titles.ShouldBe(new[] { "Open", "Later" }, ignoreOrder: true);
    }

    [Fact(DisplayName = "GET notifications returns rows newest first.")]
    public async Task GetNotifications_Order_NewestFirst()
    {
        // Arrange
        await ResetStateAsync();
        var user = await CreateVerifiedUserAsync("notifications-order@polybucket.test");
        var older = NotificationTestData.Add(
            DbContext, user.Id, "Older", new DateTime(2026, 1, 1, 0, 0, 0, DateTimeKind.Utc));
        var newer = NotificationTestData.Add(
            DbContext, user.Id, "Newer", new DateTime(2026, 6, 1, 0, 0, 0, DateTimeKind.Utc));
        await SaveNotificationsAsync();
        using var client = await ClientForAsync(user.Email);

        // Act
        var response = await client.GetAsync("/api/notifications");

        // Assert
        response.StatusCode.ShouldBe(HttpStatusCode.OK);
        var items = (await ReadJsonAsync(response)).GetProperty("items");
        items[0].GetProperty("id").GetGuid().ShouldBe(newer.Id);
        items[1].GetProperty("id").GetGuid().ShouldBe(older.Id);
    }

    [Fact(DisplayName = "When unreadOnly is true, GET notifications returns only unread rows and the unread count matches that total.")]
    public async Task GetNotifications_UnreadOnly_ReturnsUnreadRows()
    {
        // Arrange
        await ResetStateAsync();
        var user = await CreateVerifiedUserAsync("notifications-unread-only@polybucket.test");
        var readAt = new DateTime(2026, 3, 1, 0, 0, 0, DateTimeKind.Utc);
        var unread = NotificationTestData.Add(
            DbContext, user.Id, "Unread", new DateTime(2026, 3, 2, 0, 0, 0, DateTimeKind.Utc));
        NotificationTestData.Add(
            DbContext, user.Id, "Read", new DateTime(2026, 3, 3, 0, 0, 0, DateTimeKind.Utc), isRead: true, readAt: readAt);
        await SaveNotificationsAsync();
        using var client = await ClientForAsync(user.Email);

        // Act
        var response = await client.GetAsync("/api/notifications?unreadOnly=true");

        // Assert
        response.StatusCode.ShouldBe(HttpStatusCode.OK);
        var body = await ReadJsonAsync(response);
        body.GetProperty("totalCount").GetInt32().ShouldBe(1);
        body.GetProperty("unreadCount").GetInt32().ShouldBe(1);
        var items = body.GetProperty("items");
        items.GetArrayLength().ShouldBe(1);
        items[0].GetProperty("id").GetGuid().ShouldBe(unread.Id);
        items[0].GetProperty("isRead").GetBoolean().ShouldBeFalse();
    }

    [Fact(DisplayName = "The default list includes read rows and the unread count counts only unread rows.")]
    public async Task GetNotifications_DefaultList_IncludesReadRows()
    {
        // Arrange
        await ResetStateAsync();
        var user = await CreateVerifiedUserAsync("notifications-default@polybucket.test");
        var readAt = new DateTime(2026, 3, 1, 0, 0, 0, DateTimeKind.Utc);
        NotificationTestData.Add(
            DbContext, user.Id, "Unread", new DateTime(2026, 3, 2, 0, 0, 0, DateTimeKind.Utc));
        NotificationTestData.Add(
            DbContext, user.Id, "Read", new DateTime(2026, 3, 3, 0, 0, 0, DateTimeKind.Utc), isRead: true, readAt: readAt);
        await SaveNotificationsAsync();
        using var client = await ClientForAsync(user.Email);

        // Act
        var response = await client.GetAsync("/api/notifications");

        // Assert
        response.StatusCode.ShouldBe(HttpStatusCode.OK);
        var body = await ReadJsonAsync(response);
        body.GetProperty("totalCount").GetInt32().ShouldBe(2);
        body.GetProperty("unreadCount").GetInt32().ShouldBe(1);
        Titles(body).ShouldBe(new[] { "Read", "Unread" });
    }

    [Fact(DisplayName = "A page past the end returns no items and keeps the total count.")]
    public async Task GetNotifications_PagePastEnd_ReturnsEmptyItems()
    {
        // Arrange
        await ResetStateAsync();
        var user = await CreateVerifiedUserAsync("notifications-page@polybucket.test");
        NotificationTestData.Add(
            DbContext, user.Id, "Only", new DateTime(2026, 4, 1, 0, 0, 0, DateTimeKind.Utc));
        await SaveNotificationsAsync();
        using var client = await ClientForAsync(user.Email);

        // Act
        var response = await client.GetAsync("/api/notifications?page=2&pageSize=20");

        // Assert
        response.StatusCode.ShouldBe(HttpStatusCode.OK);
        var body = await ReadJsonAsync(response);
        body.GetProperty("items").GetArrayLength().ShouldBe(0);
        body.GetProperty("totalCount").GetInt32().ShouldBe(1);
        body.GetProperty("page").GetInt32().ShouldBe(2);
    }

    [Theory(DisplayName = "Out-of-range page and page size values return Bad Request.")]
    [InlineData(0, 20)]
    [InlineData(1, 0)]
    [InlineData(1, NotificationLimits.MaxPageSize + 1)]
    public async Task GetNotifications_InvalidPaging_Returns400(int page, int pageSize)
    {
        // Arrange
        await ResetStateAsync();
        var user = await CreateVerifiedUserAsync($"notifications-paging-{page}-{pageSize}@polybucket.test");
        using var client = await ClientForAsync(user.Email);

        // Act
        var response = await client.GetAsync($"/api/notifications?page={page}&pageSize={pageSize}");

        // Assert
        response.StatusCode.ShouldBe(HttpStatusCode.BadRequest);
    }

    [Fact(DisplayName = "Page size 50 is accepted.")]
    public async Task GetNotifications_MaxPageSize_Returns200()
    {
        // Arrange
        await ResetStateAsync();
        var user = await CreateVerifiedUserAsync("notifications-max-page@polybucket.test");
        NotificationTestData.Add(
            DbContext, user.Id, "One", new DateTime(2026, 4, 2, 0, 0, 0, DateTimeKind.Utc));
        await SaveNotificationsAsync();
        using var client = await ClientForAsync(user.Email);

        // Act
        var response = await client.GetAsync($"/api/notifications?page=1&pageSize={NotificationLimits.MaxPageSize}");

        // Assert
        response.StatusCode.ShouldBe(HttpStatusCode.OK);
        var body = await ReadJsonAsync(response);
        body.GetProperty("pageSize").GetInt32().ShouldBe(NotificationLimits.MaxPageSize);
        body.GetProperty("totalCount").GetInt32().ShouldBe(1);
    }

    [Fact(DisplayName = "The notification JSON has the public fields and omits internal fields.")]
    public async Task GetNotifications_Dto_OmitsInternalFields()
    {
        // Arrange
        await ResetStateAsync();
        var user = await CreateVerifiedUserAsync("notifications-dto@polybucket.test");
        var createdAt = new DateTime(2026, 5, 6, 7, 8, 9, DateTimeKind.Utc);
        var relatedId = Guid.NewGuid();
        var actorId = Guid.NewGuid();
        var row = NotificationTestData.Add(
            DbContext,
            user.Id,
            "Visible",
            createdAt,
            type: NotificationType.ModelApproved,
            priority: NotificationPriority.High,
            message: "Body text",
            actionUrl: "/models/1",
            relatedEntityId: relatedId,
            relatedEntityType: "Model",
            metadata: "secret-meta",
            dedupeKey: "dedupe-1",
            actorUserId: actorId,
            iconUrl: "https://icon.test/a.png",
            expiresAt: DateTime.UtcNow.AddHours(3));
        await SaveNotificationsAsync();
        using var client = await ClientForAsync(user.Email);

        // Act
        var response = await client.GetAsync("/api/notifications");

        // Assert
        response.StatusCode.ShouldBe(HttpStatusCode.OK);
        var item = (await ReadJsonAsync(response)).GetProperty("items")[0];
        item.GetProperty("id").GetGuid().ShouldBe(row.Id);
        item.GetProperty("type").GetString().ShouldBe(nameof(NotificationType.ModelApproved));
        item.GetProperty("priority").GetString().ShouldBe(nameof(NotificationPriority.High));
        item.GetProperty("title").GetString().ShouldBe("Visible");
        item.GetProperty("message").GetString().ShouldBe("Body text");
        item.GetProperty("actionUrl").GetString().ShouldBe("/models/1");
        item.GetProperty("relatedEntityId").GetGuid().ShouldBe(relatedId);
        item.GetProperty("relatedEntityType").GetString().ShouldBe("Model");
        item.GetProperty("isRead").GetBoolean().ShouldBeFalse();
        item.GetProperty("readAt").ValueKind.ShouldBe(JsonValueKind.Null);
        item.GetProperty("createdAt").GetDateTime().ToUniversalTime().ShouldBe(createdAt);
        var names = item.EnumerateObject().Select(property => property.Name).ToList();
        names.ShouldNotContain("metadata");
        names.ShouldNotContain("dedupeKey");
        names.ShouldNotContain("actorUserId");
        names.ShouldNotContain("iconUrl");
        names.ShouldNotContain("expiresAt");
        names.ShouldNotContain("deletedAt");
    }

    private static List<string> Titles(JsonElement body) =>
        body.GetProperty("items").EnumerateArray().Select(item => item.GetProperty("title").GetString()!).ToList();
}
