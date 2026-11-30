using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;
using Moq;
using PolyBucket.Api.Features.Users.GetFollowingHistory.Domain;
using PolyBucket.Api.Features.Users.GetFollowingHistory.Repository;
using Shouldly;
using Xunit;

namespace PolyBucket.Api.Tests.Features.Users.GetFollowingHistory;

public class GetFollowingHistoryServiceTests
{
    private static readonly DateTimeOffset Now = new(2026, 11, 30, 15, 0, 0, TimeSpan.Zero);

    [Fact(DisplayName = "When days is not 7, 30, or 90, the following history service returns InvalidDays.")]
    public async Task GetHistoryAsync_InvalidDays_ReturnsInvalidDays()
    {
        // Arrange
        var userId = Guid.NewGuid();
        var repository = new Mock<IGetFollowingHistoryRepository>();
        var service = new GetFollowingHistoryService(repository.Object, CreateTimeProvider());

        // Act
        var (outcome, result) = await service.GetHistoryAsync(
            new GetFollowingHistoryQuery { UserId = userId, RequestingUserId = userId, Days = 14 });

        // Assert
        outcome.ShouldBe(GetFollowingHistoryOutcome.InvalidDays);
        result.ShouldBeNull();
    }

    [Fact(DisplayName = "When the viewer is not the owner, the following history service returns Forbidden.")]
    public async Task GetHistoryAsync_OtherViewer_ReturnsForbidden()
    {
        // Arrange
        var repository = new Mock<IGetFollowingHistoryRepository>();
        repository
            .Setup(r => r.UserExistsAsync(It.IsAny<Guid>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync(true);
        var service = new GetFollowingHistoryService(repository.Object, CreateTimeProvider());

        // Act
        var (outcome, _) = await service.GetHistoryAsync(
            new GetFollowingHistoryQuery { UserId = Guid.NewGuid(), RequestingUserId = Guid.NewGuid(), Days = 30 });

        // Assert
        outcome.ShouldBe(GetFollowingHistoryOutcome.Forbidden);
        repository.Verify(r => r.GetFollowingSpansAsync(It.IsAny<Guid>(), It.IsAny<CancellationToken>()), Times.Never);
    }

    [Fact(DisplayName = "When the owner requests 7 days, the following history service returns one point per day with counts.")]
    public async Task GetHistoryAsync_Owner_ReturnsDailySeries()
    {
        // Arrange
        var userId = Guid.NewGuid();
        var today = Now.UtcDateTime.Date;
        var spans = new List<(DateTime CreatedAt, DateTime? DeletedAt)>
        {
            (today.AddDays(-10), null),
            (today.AddDays(-2).AddHours(3), null)
        };
        var repository = new Mock<IGetFollowingHistoryRepository>();
        repository
            .Setup(r => r.UserExistsAsync(userId, It.IsAny<CancellationToken>()))
            .ReturnsAsync(true);
        repository
            .Setup(r => r.GetFollowingSpansAsync(userId, It.IsAny<CancellationToken>()))
            .ReturnsAsync(spans);
        var service = new GetFollowingHistoryService(repository.Object, CreateTimeProvider());

        // Act
        var (outcome, result) = await service.GetHistoryAsync(
            new GetFollowingHistoryQuery { UserId = userId, RequestingUserId = userId, Days = 7 });

        // Assert
        outcome.ShouldBe(GetFollowingHistoryOutcome.Success);
        result.ShouldNotBeNull();
        result.Points.Count.ShouldBe(7);
        result.Points.First().FollowingCount.ShouldBe(1);
        result.Points.Last().Date.ShouldBe(today);
        result.Points.Last().FollowingCount.ShouldBe(2);
    }

    private static TimeProvider CreateTimeProvider()
    {
        var timeProvider = new Mock<TimeProvider>();
        timeProvider.Setup(t => t.GetUtcNow()).Returns(Now);
        return timeProvider.Object;
    }
}
