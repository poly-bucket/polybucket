using System.Text.Json;
using Moq;
using PolyBucket.Database.Entities.Email;
using PolyBucket.Email.GetEmailOutbox;
using PolyBucket.Email.Repository;
using Shouldly;

namespace PolyBucket.Email.Tests;

public class GetEmailOutboxServiceTests
{
    private readonly Mock<IEmailOutboxRepository> _repository = new();
    private readonly GetEmailOutboxService _service;

    public GetEmailOutboxServiceTests()
    {
        _service = new GetEmailOutboxService(_repository.Object);
        _repository.Setup(r => r.GetStatusCountsAsync(It.IsAny<CancellationToken>()))
            .ReturnsAsync(new Dictionary<EmailMessageStatus, int>());
        _repository.Setup(r => r.GetPageAsync(
                It.IsAny<EmailMessageStatus?>(),
                It.IsAny<int>(),
                It.IsAny<int>(),
                It.IsAny<CancellationToken>()))
            .ReturnsAsync((Array.Empty<EmailMessage>(), 0));
    }

    [Fact(DisplayName = "When page is below 1 or page size is 0, the service clamps them to 1.")]
    public async Task Get_PageBelowOneOrPageSizeZero_ClampsToOne()
    {
        // Arrange
        // Act
        var page = await _service.GetAsync(null, 0, 0);

        // Assert
        page.Page.ShouldBe(1);
        page.PageSize.ShouldBe(1);
        _repository.Verify(r => r.GetPageAsync(null, 1, 1, It.IsAny<CancellationToken>()), Times.Once);
    }

    [Fact(DisplayName = "When page size is above 100, the service clamps it to 100.")]
    public async Task Get_PageSizeAboveMax_ClampsTo100()
    {
        // Arrange
        // Act
        var page = await _service.GetAsync(null, -4, 101);

        // Assert
        page.Page.ShouldBe(1);
        page.PageSize.ShouldBe(100);
        _repository.Verify(r => r.GetPageAsync(null, 1, 100, It.IsAny<CancellationToken>()), Times.Once);
    }

    [Fact(DisplayName = "When a status filter is used, items are limited and status counts still include every status.")]
    public async Task Get_StatusFilter_KeepsFullStatusCounts()
    {
        // Arrange
        var created = new DateTime(2026, 3, 1, 12, 0, 0, DateTimeKind.Utc);
        var next = created.AddMinutes(5);
        var sent = created.AddMinutes(6);
        var failed = new EmailMessage
        {
            Id = Guid.NewGuid(),
            TemplateKey = EmailTemplateKey.PasswordReset,
            Recipient = "a@polybucket.test",
            Status = EmailMessageStatus.Failed,
            Attempts = 3,
            LastError = "smtp down",
            CreatedAt = created,
            NextAttemptAt = next,
            SentAt = sent,
            ModelJson = "{\"token\":\"live-secret\"}"
        };
        IReadOnlyList<EmailMessage> items = [failed];
        var counts = Enum.GetValues<EmailMessageStatus>().ToDictionary(
            status => status,
            status => status switch
            {
                EmailMessageStatus.Pending => 2,
                EmailMessageStatus.Failed => 1,
                _ => 0
            });
        _repository.Setup(r => r.GetPageAsync(EmailMessageStatus.Failed, 1, 25, It.IsAny<CancellationToken>()))
            .ReturnsAsync((items, 1));
        _repository.Setup(r => r.GetStatusCountsAsync(It.IsAny<CancellationToken>())).ReturnsAsync(counts);

        // Act
        var page = await _service.GetAsync(EmailMessageStatus.Failed, 1, 25);

        // Assert
        var item = page.Items.ShouldHaveSingleItem();
        item.Id.ShouldBe(failed.Id);
        item.Template.ShouldBe(EmailTemplateKey.PasswordReset);
        item.Recipient.ShouldBe("a@polybucket.test");
        item.Status.ShouldBe(EmailMessageStatus.Failed);
        item.Attempts.ShouldBe(3);
        item.LastError.ShouldBe("smtp down");
        item.CreatedAt.ShouldBe(created);
        item.NextAttemptAt.ShouldBe(next);
        item.SentAt.ShouldBe(sent);
        page.TotalCount.ShouldBe(1);
        page.StatusCounts[EmailMessageStatus.Pending].ShouldBe(2);
        page.StatusCounts[EmailMessageStatus.Failed].ShouldBe(1);
        page.StatusCounts.Count.ShouldBe(Enum.GetValues<EmailMessageStatus>().Length);
        JsonSerializer.Serialize(page).ShouldNotContain("live-secret");
    }

    [Fact(DisplayName = "When the outbox is empty, the page keeps a zero total and zero total pages.")]
    public async Task Get_EmptyPage_TotalPagesIsZero()
    {
        // Arrange
        var counts = Enum.GetValues<EmailMessageStatus>().ToDictionary(status => status, _ => 0);
        _repository.Setup(r => r.GetStatusCountsAsync(It.IsAny<CancellationToken>())).ReturnsAsync(counts);

        // Act
        var page = await _service.GetAsync(null, 2, 10);

        // Assert
        page.Items.ShouldBeEmpty();
        page.TotalCount.ShouldBe(0);
        page.TotalPages.ShouldBe(0);
        page.Page.ShouldBe(2);
        page.PageSize.ShouldBe(10);
        page.StatusCounts.Values.ShouldAllBe(count => count == 0);
    }
}
