using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;
using Moq;
using PolyBucket.Api.Features.Users.GetLikeHistory.Domain;
using PolyBucket.Api.Features.Users.GetLikeHistory.Repository;
using Shouldly;
using Xunit;

namespace PolyBucket.Api.Tests.Features.Users.GetLikeHistory;

public class GetLikeHistoryServiceTests
{
    private static readonly DateTimeOffset Now = new(2026, 11, 30, 15, 0, 0, TimeSpan.Zero);

    [Fact(DisplayName = "When days is not 7, 30, or 90, the like history service returns InvalidDays.")]
    public async Task GetHistoryAsync_InvalidDays_ReturnsInvalidDays()
    {
        // Arrange
        var userId = Guid.NewGuid();
        var repository = new Mock<IGetLikeHistoryRepository>();
        var service = new GetLikeHistoryService(repository.Object, CreateTimeProvider());

        // Act
        var (outcome, result) = await service.GetHistoryAsync(
            new GetLikeHistoryQuery { UserId = userId, RequestingUserId = userId, Days = 60 });

        // Assert
        outcome.ShouldBe(GetLikeHistoryOutcome.InvalidDays);
        result.ShouldBeNull();
    }

    [Fact(DisplayName = "When the user does not exist, the like history service returns UserNotFound.")]
    public async Task GetHistoryAsync_MissingUser_ReturnsUserNotFound()
    {
        // Arrange
        var userId = Guid.NewGuid();
        var repository = new Mock<IGetLikeHistoryRepository>();
        repository
            .Setup(r => r.UserExistsAsync(userId, It.IsAny<CancellationToken>()))
            .ReturnsAsync(false);
        var service = new GetLikeHistoryService(repository.Object, CreateTimeProvider());

        // Act
        var (outcome, _) = await service.GetHistoryAsync(
            new GetLikeHistoryQuery { UserId = userId, RequestingUserId = userId, Days = 30 });

        // Assert
        outcome.ShouldBe(GetLikeHistoryOutcome.UserNotFound);
    }

    [Fact(DisplayName = "When the viewer is not the owner, the like history service returns Forbidden.")]
    public async Task GetHistoryAsync_OtherViewer_ReturnsForbidden()
    {
        // Arrange
        var repository = new Mock<IGetLikeHistoryRepository>();
        repository
            .Setup(r => r.UserExistsAsync(It.IsAny<Guid>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync(true);
        var service = new GetLikeHistoryService(repository.Object, CreateTimeProvider());

        // Act
        var (outcome, _) = await service.GetHistoryAsync(
            new GetLikeHistoryQuery { UserId = Guid.NewGuid(), RequestingUserId = Guid.NewGuid(), Days = 30 });

        // Assert
        outcome.ShouldBe(GetLikeHistoryOutcome.Forbidden);
        repository.Verify(r => r.GetLikeSpansAsync(It.IsAny<Guid>(), It.IsAny<CancellationToken>()), Times.Never);
    }

    [Fact(DisplayName = "When a like is removed during the window, the like history service lowers the count on later days.")]
    public async Task GetHistoryAsync_RemovedLike_DropsCountOnLaterDays()
    {
        // Arrange
        var userId = Guid.NewGuid();
        var today = Now.UtcDateTime.Date;
        var spans = new List<(DateTime CreatedAt, DateTime? DeletedAt)>
        {
            (today.AddDays(-20), today.AddDays(-3).AddHours(2)),
            (today.AddDays(-20), null)
        };
        var repository = new Mock<IGetLikeHistoryRepository>();
        repository
            .Setup(r => r.UserExistsAsync(userId, It.IsAny<CancellationToken>()))
            .ReturnsAsync(true);
        repository
            .Setup(r => r.GetLikeSpansAsync(userId, It.IsAny<CancellationToken>()))
            .ReturnsAsync(spans);
        var service = new GetLikeHistoryService(repository.Object, CreateTimeProvider());

        // Act
        var (outcome, result) = await service.GetHistoryAsync(
            new GetLikeHistoryQuery { UserId = userId, RequestingUserId = userId, Days = 7 });

        // Assert
        outcome.ShouldBe(GetLikeHistoryOutcome.Success);
        result.ShouldNotBeNull();
        result.Points.Count.ShouldBe(7);
        result.Points.Single(p => p.Date == today.AddDays(-4)).LikeCount.ShouldBe(2);
        result.Points.Single(p => p.Date == today.AddDays(-3)).LikeCount.ShouldBe(1);
        result.Points.Last().LikeCount.ShouldBe(1);
    }

    private static TimeProvider CreateTimeProvider()
    {
        var timeProvider = new Mock<TimeProvider>();
        timeProvider.Setup(t => t.GetUtcNow()).Returns(Now);
        return timeProvider.Object;
    }
}
