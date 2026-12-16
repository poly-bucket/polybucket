using Microsoft.Extensions.Logging.Abstractions;
using Moq;
using PolyBucket.Database.Entities.Email;
using PolyBucket.Email.Domain;
using PolyBucket.Email.Repository;
using PolyBucket.Email.RetryEmailMessage;
using Shouldly;

namespace PolyBucket.Email.Tests;

public class RetryEmailMessageServiceTests
{
    private readonly Mock<IEmailOutboxRepository> _repository = new();
    private readonly Mock<IEmailDispatchSignal> _signal = new();
    private readonly RetryEmailMessageService _service;

    public RetryEmailMessageServiceTests()
    {
        _service = new RetryEmailMessageService(
            _repository.Object,
            _signal.Object,
            TimeProvider.System,
            NullLogger<RetryEmailMessageService>.Instance);
    }

    [Fact(DisplayName = "When the message does not exist, retry throws not found and does not signal the dispatcher.")]
    public async Task Retry_UnknownId_ThrowsNotFound()
    {
        // Arrange
        var id = Guid.NewGuid();
        _repository.Setup(r => r.GetByIdAsync(id, It.IsAny<CancellationToken>())).ReturnsAsync((EmailMessage?)null);

        // Act
        var exception = await Should.ThrowAsync<NotFoundException>(() => _service.RetryAsync(id));

        // Assert
        exception.Message.ShouldContain(id.ToString());
        _repository.Verify(r => r.RequeueAsync(It.IsAny<Guid>(), It.IsAny<DateTime>(), It.IsAny<CancellationToken>()), Times.Never);
        _signal.Verify(s => s.Notify(), Times.Never);
    }

    [Theory(DisplayName = "When the message is pending, sending, or sent, retry is rejected and the queue is not changed.")]
    [InlineData(EmailMessageStatus.Pending)]
    [InlineData(EmailMessageStatus.Sending)]
    [InlineData(EmailMessageStatus.Sent)]
    public async Task Retry_NotRetryable_ThrowsConflict(EmailMessageStatus status)
    {
        // Arrange
        var id = Guid.NewGuid();
        _repository.Setup(r => r.GetByIdAsync(id, It.IsAny<CancellationToken>()))
            .ReturnsAsync(new EmailMessage { Id = id, Status = status });

        // Act
        var exception = await Should.ThrowAsync<ConflictException>(() => _service.RetryAsync(id));

        // Assert
        exception.Message.ShouldContain(status.ToString());
        _repository.Verify(r => r.RequeueAsync(It.IsAny<Guid>(), It.IsAny<DateTime>(), It.IsAny<CancellationToken>()), Times.Never);
        _signal.Verify(s => s.Notify(), Times.Never);
    }

    [Theory(DisplayName = "When the message is failed or dead-lettered, retry requeues it and signals the dispatcher.")]
    [InlineData(EmailMessageStatus.Failed)]
    [InlineData(EmailMessageStatus.DeadLetter)]
    public async Task Retry_FailedOrDeadLetter_RequeuesAndSignals(EmailMessageStatus status)
    {
        // Arrange
        var id = Guid.NewGuid();
        _repository.Setup(r => r.GetByIdAsync(id, It.IsAny<CancellationToken>()))
            .ReturnsAsync(new EmailMessage { Id = id, Status = status });
        _repository.Setup(r => r.RequeueAsync(id, It.IsAny<DateTime>(), It.IsAny<CancellationToken>())).ReturnsAsync(true);

        // Act
        await _service.RetryAsync(id);

        // Assert
        _repository.Verify(r => r.RequeueAsync(id, It.IsAny<DateTime>(), It.IsAny<CancellationToken>()), Times.Once);
        _signal.Verify(s => s.Notify(), Times.Once);
    }

    [Fact(DisplayName = "When the message changes state during retry, the service reports a conflict and does not signal the dispatcher.")]
    public async Task Retry_RequeueLostRace_ThrowsConflict()
    {
        // Arrange
        var id = Guid.NewGuid();
        _repository.Setup(r => r.GetByIdAsync(id, It.IsAny<CancellationToken>()))
            .ReturnsAsync(new EmailMessage { Id = id, Status = EmailMessageStatus.Failed });
        _repository.Setup(r => r.RequeueAsync(id, It.IsAny<DateTime>(), It.IsAny<CancellationToken>())).ReturnsAsync(false);

        // Act
        var exception = await Should.ThrowAsync<ConflictException>(() => _service.RetryAsync(id));

        // Assert
        exception.Message.ShouldContain("changed state");
        _signal.Verify(s => s.Notify(), Times.Never);
    }
}
