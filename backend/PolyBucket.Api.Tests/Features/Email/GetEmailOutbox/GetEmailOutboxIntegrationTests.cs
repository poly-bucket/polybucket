using System.Net;
using System.Net.Http.Json;
using System.Text.Json;
using PolyBucket.Api.Tests.Features.Email;
using Shouldly;

namespace PolyBucket.Api.Tests.Features.Email.GetEmailOutbox;

[Collection("TestCollection")]
public class GetEmailOutboxIntegrationTests : EmailIntegrationTest
{
    public GetEmailOutboxIntegrationTests(TestCollectionFixture testFixture) : base(testFixture)
    {
    }

    [Fact(DisplayName = "When the caller is anonymous, GET /api/admin/email/outbox returns Unauthorized.")]
    public async Task GetEmailOutbox_Anonymous_ReturnsUnauthorized()
    {
        // Arrange
        await ResetStateAsync();
        using var client = Factory.CreateClient();

        // Act
        var response = await client.GetAsync(OutboxUrl);

        // Assert
        response.StatusCode.ShouldBe(HttpStatusCode.Unauthorized);
    }

    [Fact(DisplayName = "When the caller lacks system settings, GET /api/admin/email/outbox returns Forbidden.")]
    public async Task GetEmailOutbox_User_ReturnsForbidden()
    {
        // Arrange
        await ResetStateAsync();
        using var client = await ClientFor("outbox-user@polybucket.test", "User");

        // Act
        var response = await client.GetAsync(OutboxUrl);

        // Assert
        response.StatusCode.ShouldBe(HttpStatusCode.Forbidden);
    }

    [Fact(DisplayName = "When the extra role has system settings, GET /api/admin/email/outbox returns Ok.")]
    public async Task GetEmailOutbox_ExtraRole_ReturnsOk()
    {
        // Arrange
        await ResetStateAsync();
        using var client = await ClientWithSystemSettingsPermission("outbox-extra@polybucket.test");

        // Act
        var response = await client.GetAsync(OutboxUrl);

        // Assert
        response.StatusCode.ShouldBe(HttpStatusCode.OK);
    }

    [Fact(DisplayName = "When the outbox is empty, the page is empty and every status count is zero.")]
    public async Task GetEmailOutbox_Empty_ReturnsZeroCounts()
    {
        // Arrange
        await ResetStateAsync();
        var (client, _) = await AdminClient("outbox-empty@polybucket.test");
        using var _client = client;

        // Act
        var response = await client.GetAsync(OutboxUrl);

        // Assert
        response.StatusCode.ShouldBe(HttpStatusCode.OK);
        using var doc = JsonDocument.Parse(await response.Content.ReadAsStringAsync());
        doc.RootElement.GetProperty("totalCount").GetInt32().ShouldBe(0);
        doc.RootElement.GetProperty("items").GetArrayLength().ShouldBe(0);
        var counts = doc.RootElement.GetProperty("statusCounts");
        foreach (var status in Enum.GetValues<EmailMessageStatus>())
        {
            counts.GetProperty(status.ToString()).GetInt32().ShouldBe(0);
        }
    }

    [Fact(DisplayName = "When page or page size is outside the allowed range, the outbox clamps them and returns Ok.")]
    public async Task GetEmailOutbox_PagingOutsideRange_Clamps()
    {
        // Arrange
        await ResetStateAsync();
        var (client, _) = await AdminClient("outbox-page@polybucket.test");
        using var _client = client;
        await SeedOutboxMessageAsync(EmailMessageStatus.Pending, "one@polybucket.test");
        await SeedOutboxMessageAsync(EmailMessageStatus.Pending, "two@polybucket.test");

        // Act
        var low = await client.GetAsync($"{OutboxUrl}?page=0&pageSize=0");
        var high = await client.GetAsync($"{OutboxUrl}?page=-4&pageSize=101");

        // Assert
        low.StatusCode.ShouldBe(HttpStatusCode.OK);
        high.StatusCode.ShouldBe(HttpStatusCode.OK);
        using var lowDoc = JsonDocument.Parse(await low.Content.ReadAsStringAsync());
        using var highDoc = JsonDocument.Parse(await high.Content.ReadAsStringAsync());
        lowDoc.RootElement.GetProperty("page").GetInt32().ShouldBe(1);
        lowDoc.RootElement.GetProperty("pageSize").GetInt32().ShouldBe(1);
        lowDoc.RootElement.GetProperty("items").GetArrayLength().ShouldBe(1);
        highDoc.RootElement.GetProperty("page").GetInt32().ShouldBe(1);
        highDoc.RootElement.GetProperty("pageSize").GetInt32().ShouldBe(100);
        highDoc.RootElement.GetProperty("items").GetArrayLength().ShouldBe(2);
    }

    [Fact(DisplayName = "When the page is past the end, the outbox is empty and totalCount stays.")]
    public async Task GetEmailOutbox_PagePastEnd_IsEmpty()
    {
        // Arrange
        await ResetStateAsync();
        var (client, _) = await AdminClient("outbox-past@polybucket.test");
        using var _client = client;
        await SeedOutboxMessageAsync(EmailMessageStatus.Sent, "kept@polybucket.test");

        // Act
        var response = await client.GetAsync($"{OutboxUrl}?page=2&pageSize=25");

        // Assert
        response.StatusCode.ShouldBe(HttpStatusCode.OK);
        using var doc = JsonDocument.Parse(await response.Content.ReadAsStringAsync());
        doc.RootElement.GetProperty("items").GetArrayLength().ShouldBe(0);
        doc.RootElement.GetProperty("totalCount").GetInt32().ShouldBe(1);
    }

    [Fact(DisplayName = "When a status filter is used, only those rows are returned and the other status counts stay.")]
    public async Task GetEmailOutbox_StatusFilter_KeepsOtherCounts()
    {
        // Arrange
        await ResetStateAsync();
        var (client, _) = await AdminClient("outbox-filter@polybucket.test");
        using var _client = client;
        await SeedOutboxMessageAsync(EmailMessageStatus.Failed, "failed@polybucket.test", lastError: "421");
        await SeedOutboxMessageAsync(EmailMessageStatus.Pending, "pending@polybucket.test");

        // Act
        var response = await client.GetAsync($"{OutboxUrl}?status=Failed");

        // Assert
        response.StatusCode.ShouldBe(HttpStatusCode.OK);
        using var doc = JsonDocument.Parse(await response.Content.ReadAsStringAsync());
        var items = doc.RootElement.GetProperty("items");
        items.GetArrayLength().ShouldBe(1);
        items[0].GetProperty("status").GetString().ShouldBe("Failed");
        items[0].GetProperty("recipient").GetString().ShouldBe("failed@polybucket.test");
        items[0].GetProperty("lastError").GetString().ShouldBe("421");
        var counts = doc.RootElement.GetProperty("statusCounts");
        counts.GetProperty("Failed").GetInt32().ShouldBe(1);
        counts.GetProperty("Pending").GetInt32().ShouldBe(1);
        counts.GetProperty("Sent").GetInt32().ShouldBe(0);
    }

    [Fact(DisplayName = "When several messages exist, the outbox lists the newest first and omits the model JSON.")]
    public async Task GetEmailOutbox_NewestFirst_OmitsModelJson()
    {
        // Arrange
        await ResetStateAsync();
        var (client, _) = await AdminClient("outbox-order@polybucket.test");
        using var _client = client;
        await SeedOutboxMessageAsync(
            EmailMessageStatus.Sent,
            "older@polybucket.test",
            createdAt: DateTime.UtcNow.AddMinutes(-10),
            modelJson: "{\"actionUrl\":\"https://example.com/reset?token=live-secret\"}");
        await SeedOutboxMessageAsync(
            EmailMessageStatus.Pending,
            "newer@polybucket.test",
            createdAt: DateTime.UtcNow,
            modelJson: "{\"actionUrl\":\"https://example.com/reset?token=live-secret\"}");

        // Act
        var response = await client.GetAsync(OutboxUrl);

        // Assert
        response.StatusCode.ShouldBe(HttpStatusCode.OK);
        var json = await response.Content.ReadAsStringAsync();
        json.ShouldNotContain("modelJson");
        json.ShouldNotContain("live-secret");
        using var doc = JsonDocument.Parse(json);
        var items = doc.RootElement.GetProperty("items");
        items.GetArrayLength().ShouldBe(2);
        items[0].GetProperty("recipient").GetString().ShouldBe("newer@polybucket.test");
        items[1].GetProperty("recipient").GetString().ShouldBe("older@polybucket.test");
    }

    [Fact(DisplayName = "When the status query is not a known value, GET /api/admin/email/outbox returns BadRequest.")]
    public async Task GetEmailOutbox_InvalidStatus_ReturnsBadRequest()
    {
        // Arrange
        await ResetStateAsync();
        var (client, _) = await AdminClient("outbox-status@polybucket.test");
        using var _client = client;

        // Act
        var response = await client.GetAsync($"{OutboxUrl}?status=NotAStatus");

        // Assert
        response.StatusCode.ShouldBe(HttpStatusCode.BadRequest);
    }
}
