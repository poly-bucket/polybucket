using System;
using System.Collections.Generic;
using System.Threading;
using System.Threading.Tasks;
using Moq;
using PolyBucket.Api.Features.Notifications.GetNotifications.Domain;
using PolyBucket.Api.Features.Notifications.GetNotifications.Repository;
using Shouldly;
using Xunit;

namespace PolyBucket.Api.Tests.Features.Notifications.GetNotifications;

public class GetNotificationsServiceTests
{
    private static readonly DateTimeOffset Clock = new(2026, 12, 16, 14, 0, 0, TimeSpan.Zero);

    private readonly Mock<IGetNotificationsRepository> _repository = new();
    private readonly Mock<TimeProvider> _time = new();

    public GetNotificationsServiceTests()
    {
        _time.Setup(t => t.GetUtcNow()).Returns(Clock);
    }

    private GetNotificationsService CreateService() => new(_repository.Object, _time.Object);

    [Fact(DisplayName = "When unreadOnly is true, the unread count is the page total and the unread query is not called.")]
    public async Task GetNotificationsAsync_UnreadOnly_UsesPageTotal()
    {
        // Arrange
        var userId = Guid.NewGuid();
        IReadOnlyList<Notification> items = new List<Notification>
        {
            new() { Id = Guid.NewGuid(), Title = "Hello", Message = "Body" }
        };
        _repository
            .Setup(r => r.GetPageAsync(userId, true, 1, 20, Clock.UtcDateTime, It.IsAny<CancellationToken>()))
            .ReturnsAsync((items, 4));
        var service = CreateService();

        // Act
        var result = await service.GetNotificationsAsync(userId, true, 1, 20, CancellationToken.None);

        // Assert
        result.TotalCount.ShouldBe(4);
        result.UnreadCount.ShouldBe(4);
        result.Page.ShouldBe(1);
        result.PageSize.ShouldBe(20);
        result.TotalPages.ShouldBe(1);
        result.Items.Count.ShouldBe(1);
        result.Items[0].Title.ShouldBe("Hello");
        _repository.Verify(r => r.CountUnreadAsync(It.IsAny<Guid>(), It.IsAny<DateTime>(), It.IsAny<CancellationToken>()), Times.Never);
        _repository.Verify(r => r.GetPageAsync(userId, true, 1, 20, Clock.UtcDateTime, It.IsAny<CancellationToken>()), Times.Once);
    }

    [Fact(DisplayName = "When unreadOnly is false, the unread count comes from the unread query and the repository receives the clock time.")]
    public async Task GetNotificationsAsync_AllRows_UsesUnreadQueryAndClock()
    {
        // Arrange
        var userId = Guid.NewGuid();
        IReadOnlyList<Notification> items = Array.Empty<Notification>();
        _repository
            .Setup(r => r.GetPageAsync(userId, false, 1, 20, Clock.UtcDateTime, It.IsAny<CancellationToken>()))
            .ReturnsAsync((items, 5));
        _repository
            .Setup(r => r.CountUnreadAsync(userId, Clock.UtcDateTime, It.IsAny<CancellationToken>()))
            .ReturnsAsync(2);
        var service = CreateService();

        // Act
        var result = await service.GetNotificationsAsync(userId, false, 1, 20, CancellationToken.None);

        // Assert
        result.TotalCount.ShouldBe(5);
        result.UnreadCount.ShouldBe(2);
        result.TotalPages.ShouldBe(1);
        _repository.Verify(r => r.GetPageAsync(userId, false, 1, 20, Clock.UtcDateTime, It.IsAny<CancellationToken>()), Times.Once);
        _repository.Verify(r => r.CountUnreadAsync(userId, Clock.UtcDateTime, It.IsAny<CancellationToken>()), Times.Once);
    }

    [Theory(DisplayName = "Total pages is 0 for an empty page and rounds up when the last page is partial.")]
    [InlineData(0, 20, 0)]
    [InlineData(21, 20, 2)]
    public async Task GetNotificationsAsync_TotalPages_RoundsUp(int total, int pageSize, int expectedPages)
    {
        // Arrange
        var userId = Guid.NewGuid();
        IReadOnlyList<Notification> items = Array.Empty<Notification>();
        _repository
            .Setup(r => r.GetPageAsync(userId, true, 1, pageSize, Clock.UtcDateTime, It.IsAny<CancellationToken>()))
            .ReturnsAsync((items, total));
        var service = CreateService();

        // Act
        var result = await service.GetNotificationsAsync(userId, true, 1, pageSize, CancellationToken.None);

        // Assert
        result.TotalCount.ShouldBe(total);
        result.UnreadCount.ShouldBe(total);
        result.TotalPages.ShouldBe(expectedPages);
        _repository.Verify(r => r.GetPageAsync(userId, true, 1, pageSize, Clock.UtcDateTime, It.IsAny<CancellationToken>()), Times.Once);
    }
}
