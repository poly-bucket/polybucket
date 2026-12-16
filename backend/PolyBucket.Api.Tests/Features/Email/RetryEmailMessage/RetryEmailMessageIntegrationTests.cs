using System.Net;
using System.Net.Http.Json;
using PolyBucket.Api.Tests.Features.Email;
using Shouldly;

namespace PolyBucket.Api.Tests.Features.Email.RetryEmailMessage;

[Collection("TestCollection")]
public class RetryEmailMessageIntegrationTests : EmailIntegrationTest
{
    public RetryEmailMessageIntegrationTests(TestCollectionFixture testFixture) : base(testFixture)
    {
    }

    [Fact(DisplayName = "When the caller is anonymous, retry returns Unauthorized.")]
    public async Task RetryEmailMessage_Anonymous_ReturnsUnauthorized()
    {
        // Arrange
        await ResetStateAsync();
        using var client = Factory.CreateClient();

        // Act
        var response = await client.PostAsync(RetryUrl(Guid.NewGuid()), null);

        // Assert
        response.StatusCode.ShouldBe(HttpStatusCode.Unauthorized);
    }

    [Fact(DisplayName = "When the caller lacks system settings, retry returns Forbidden.")]
    public async Task RetryEmailMessage_User_ReturnsForbidden()
    {
        // Arrange
        await ResetStateAsync();
        using var client = await ClientFor("retry-user@polybucket.test", "User");
        var message = await SeedOutboxMessageAsync(EmailMessageStatus.Failed, "retry-user-row@polybucket.test");

        // Act
        var response = await client.PostAsync(RetryUrl(message.Id), null);

        // Assert
        response.StatusCode.ShouldBe(HttpStatusCode.Forbidden);
    }

    [Fact(DisplayName = "When the extra role has system settings, a failed message can be retried.")]
    public async Task RetryEmailMessage_ExtraRole_ReturnsNoContent()
    {
        // Arrange
        await ResetStateAsync();
        using var client = await ClientWithSystemSettingsPermission("retry-extra@polybucket.test");
        var message = await SeedOutboxMessageAsync(EmailMessageStatus.Failed, "retry-extra-row@polybucket.test");

        // Act
        var response = await client.PostAsync(RetryUrl(message.Id), null);

        // Assert
        response.StatusCode.ShouldBe(HttpStatusCode.NoContent);
    }

    [Fact(DisplayName = "When the message id is unknown, retry returns NotFound.")]
    public async Task RetryEmailMessage_UnknownId_ReturnsNotFound()
    {
        // Arrange
        await ResetStateAsync();
        var (client, _) = await AdminClient("retry-missing@polybucket.test");
        using var _client = client;

        // Act
        var response = await client.PostAsync(RetryUrl(Guid.NewGuid()), null);

        // Assert
        response.StatusCode.ShouldBe(HttpStatusCode.NotFound);
    }

    [Fact(DisplayName = "When the message id is not a guid, retry returns NotFound.")]
    public async Task RetryEmailMessage_MalformedId_ReturnsNotFound()
    {
        // Arrange
        await ResetStateAsync();
        var (client, _) = await AdminClient("retry-malformed@polybucket.test");
        using var _client = client;

        // Act
        var response = await client.PostAsync($"{OutboxUrl}/not-a-guid/retry", null);

        // Assert
        response.StatusCode.ShouldBe(HttpStatusCode.NotFound);
    }

    [Fact(DisplayName = "When the message is pending, sending, or sent, retry returns Conflict and the row stays.")]
    public async Task RetryEmailMessage_NotRetryable_ReturnsConflict()
    {
        // Arrange
        await ResetStateAsync();
        var (client, _) = await AdminClient("retry-open@polybucket.test");
        using var _client = client;
        var lockedUntil = DateTime.UtcNow.AddHours(1);
        var pending = await SeedOutboxMessageAsync(EmailMessageStatus.Pending, "pending@polybucket.test", attempts: 2, lockedUntil: lockedUntil);
        var sending = await SeedOutboxMessageAsync(EmailMessageStatus.Sending, "sending@polybucket.test", attempts: 2, lockedUntil: lockedUntil);
        var sent = await SeedOutboxMessageAsync(EmailMessageStatus.Sent, "sent@polybucket.test", attempts: 1);

        // Act
        var pendingResponse = await client.PostAsync(RetryUrl(pending.Id), null);
        var sendingResponse = await client.PostAsync(RetryUrl(sending.Id), null);
        var sentResponse = await client.PostAsync(RetryUrl(sent.Id), null);

        // Assert
        pendingResponse.StatusCode.ShouldBe(HttpStatusCode.Conflict);
        sendingResponse.StatusCode.ShouldBe(HttpStatusCode.Conflict);
        sentResponse.StatusCode.ShouldBe(HttpStatusCode.Conflict);
        var pendingRow = await ReloadMessageAsync(pending.Id);
        var sendingRow = await ReloadMessageAsync(sending.Id);
        var sentRow = await ReloadMessageAsync(sent.Id);
        pendingRow.Status.ShouldBe(EmailMessageStatus.Pending);
        pendingRow.Attempts.ShouldBe(2);
        pendingRow.LockedUntil.ShouldNotBeNull();
        sendingRow.Status.ShouldBe(EmailMessageStatus.Sending);
        sendingRow.Attempts.ShouldBe(2);
        sentRow.Status.ShouldBe(EmailMessageStatus.Sent);
        sentRow.Attempts.ShouldBe(1);
    }

    [Fact(DisplayName = "When a failed message is retried, it becomes pending, and a second retry returns Conflict.")]
    public async Task RetryEmailMessage_Failed_RequeuesThenConflicts()
    {
        // Arrange
        await ResetStateAsync();
        var (client, _) = await AdminClient("retry-failed@polybucket.test");
        using var _client = client;
        var message = await SeedOutboxMessageAsync(
            EmailMessageStatus.Failed,
            "failed@polybucket.test",
            attempts: 4,
            nextAttemptAt: DateTime.UtcNow.AddDays(2),
            lockedUntil: DateTime.UtcNow.AddHours(1),
            lastError: "421 try again");

        // Act
        var first = await client.PostAsync(RetryUrl(message.Id), null);
        var row = await ReloadMessageAsync(message.Id);
        var second = await client.PostAsync(RetryUrl(message.Id), null);
        var afterSecond = await ReloadMessageAsync(message.Id);

        // Assert
        first.StatusCode.ShouldBe(HttpStatusCode.NoContent);
        row.Status.ShouldBe(EmailMessageStatus.Pending);
        row.Attempts.ShouldBe(0);
        row.LockedUntil.ShouldBeNull();
        row.NextAttemptAt.ShouldBeGreaterThan(DateTime.UtcNow.AddMinutes(-1));
        row.NextAttemptAt.ShouldBeLessThan(DateTime.UtcNow.AddMinutes(1));
        second.StatusCode.ShouldBe(HttpStatusCode.Conflict);
        afterSecond.Status.ShouldBe(EmailMessageStatus.Pending);
        afterSecond.Attempts.ShouldBe(0);
    }

    [Fact(DisplayName = "When a dead-lettered message is retried, it becomes pending with the attempt count reset.")]
    public async Task RetryEmailMessage_DeadLetter_Requeues()
    {
        // Arrange
        await ResetStateAsync();
        var (client, _) = await AdminClient("retry-dead@polybucket.test");
        using var _client = client;
        var message = await SeedOutboxMessageAsync(
            EmailMessageStatus.DeadLetter,
            "dead@polybucket.test",
            attempts: 5,
            lockedUntil: DateTime.UtcNow.AddHours(1),
            lastError: "550 permanent");

        // Act
        var response = await client.PostAsync(RetryUrl(message.Id), null);
        var row = await ReloadMessageAsync(message.Id);

        // Assert
        response.StatusCode.ShouldBe(HttpStatusCode.NoContent);
        row.Status.ShouldBe(EmailMessageStatus.Pending);
        row.Attempts.ShouldBe(0);
        row.LockedUntil.ShouldBeNull();
        row.NextAttemptAt.ShouldBeGreaterThan(DateTime.UtcNow.AddMinutes(-1));
    }
}
