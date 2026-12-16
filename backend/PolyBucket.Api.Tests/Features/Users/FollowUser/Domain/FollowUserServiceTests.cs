using Moq;
using PolyBucket.Api.Features.Notifications.Domain;
using PolyBucket.Api.Features.Users.FollowUser.Domain;
using PolyBucket.Api.Features.Users.FollowUser.Repository;
using PolyBucket.Database.Entities.Models;
using PolyBucket.Database.Entities.Notifications;
using PolyBucket.Database.Entities.Users;
using Shouldly;
using Xunit;

namespace PolyBucket.Api.Tests.Features.Users.FollowUser.Domain;

public class FollowUserServiceTests
{
    private static readonly DateTimeOffset Now = new(2026, 3, 4, 5, 6, 7, TimeSpan.Zero);

    [Fact(DisplayName = "When the caller follows themselves, the service returns SelfFollow.")]
    public async Task Follow_Self_ReturnsSelfFollow()
    {
        // Arrange
        var userId = Guid.NewGuid();
        var repository = new Mock<IFollowUserRepository>();
        var publisher = new Mock<INotificationPublisher>();
        var service = Service(repository, publisher);

        // Act
        var outcome = await service.FollowAsync(userId, userId, CancellationToken.None);

        // Assert
        outcome.ShouldBe(FollowUserOutcome.SelfFollow);
        repository.Verify(r => r.GetActiveTargetUserAsync(It.IsAny<Guid>(), It.IsAny<CancellationToken>()), Times.Never);
        publisher.Verify(p => p.PublishAsync(It.IsAny<NotificationRequest>(), It.IsAny<CancellationToken>()), Times.Never);
    }

    [Fact(DisplayName = "When the target user is missing, the service returns TargetNotFound.")]
    public async Task Follow_MissingTarget_ReturnsTargetNotFound()
    {
        // Arrange
        var repository = new Mock<IFollowUserRepository>();
        repository
            .Setup(r => r.GetActiveTargetUserAsync(It.IsAny<Guid>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync((User?)null);
        var publisher = new Mock<INotificationPublisher>();
        var service = Service(repository, publisher);

        // Act
        var outcome = await service.FollowAsync(Guid.NewGuid(), Guid.NewGuid(), CancellationToken.None);

        // Assert
        outcome.ShouldBe(FollowUserOutcome.TargetNotFound);
        publisher.Verify(p => p.PublishAsync(It.IsAny<NotificationRequest>(), It.IsAny<CancellationToken>()), Times.Never);
    }

    [Fact(DisplayName = "When the target user is banned, the service returns TargetBanned.")]
    public async Task Follow_BannedTarget_ReturnsTargetBanned()
    {
        // Arrange
        var target = Target();
        target.IsBanned = true;
        var repository = TargetRepository(target);
        var publisher = new Mock<INotificationPublisher>();
        var service = Service(repository, publisher);

        // Act
        var outcome = await service.FollowAsync(Guid.NewGuid(), target.Id, CancellationToken.None);

        // Assert
        outcome.ShouldBe(FollowUserOutcome.TargetBanned);
        publisher.Verify(p => p.PublishAsync(It.IsAny<NotificationRequest>(), It.IsAny<CancellationToken>()), Times.Never);
    }

    [Fact(DisplayName = "When the target profile is private, the service returns TargetPrivate.")]
    public async Task Follow_PrivateTarget_ReturnsTargetPrivate()
    {
        // Arrange
        var target = Target();
        target.IsProfilePublic = false;
        var repository = TargetRepository(target);
        var publisher = new Mock<INotificationPublisher>();
        var service = Service(repository, publisher);

        // Act
        var outcome = await service.FollowAsync(Guid.NewGuid(), target.Id, CancellationToken.None);

        // Assert
        outcome.ShouldBe(FollowUserOutcome.TargetPrivate);
        publisher.Verify(p => p.PublishAsync(It.IsAny<NotificationRequest>(), It.IsAny<CancellationToken>()), Times.Never);
    }

    [Fact(DisplayName = "When the caller already follows the target, the service does not publish a notification.")]
    public async Task Follow_AlreadyFollowing_DoesNotPublish()
    {
        // Arrange
        var followerId = Guid.NewGuid();
        var target = Target();
        var repository = TargetRepository(target);
        repository
            .Setup(r => r.GetActiveFollowAsync(followerId, target.Id, It.IsAny<CancellationToken>()))
            .ReturnsAsync(new UserFollow { Id = Guid.NewGuid(), FollowerUserId = followerId, FollowedUserId = target.Id });
        var publisher = new Mock<INotificationPublisher>();
        var service = Service(repository, publisher);

        // Act
        var outcome = await service.FollowAsync(followerId, target.Id, CancellationToken.None);

        // Assert
        outcome.ShouldBe(FollowUserOutcome.AlreadyFollowing);
        publisher.Verify(p => p.PublishAsync(It.IsAny<NotificationRequest>(), It.IsAny<CancellationToken>()), Times.Never);
        repository.Verify(r => r.AddFollowAsync(It.IsAny<Guid>(), It.IsAny<Guid>(), It.IsAny<Guid>(), It.IsAny<DateTime>(), It.IsAny<CancellationToken>()), Times.Never);
    }

    [Fact(DisplayName = "When the follow is new, the service stores it and publishes UserFollowed.")]
    public async Task Follow_FirstSuccess_PublishesNotification()
    {
        // Arrange
        var followerId = Guid.NewGuid();
        var target = Target();
        var follow = new UserFollow { Id = Guid.NewGuid(), FollowerUserId = followerId, FollowedUserId = target.Id };
        var repository = TargetRepository(target);
        repository
            .Setup(r => r.GetActiveFollowAsync(followerId, target.Id, It.IsAny<CancellationToken>()))
            .ReturnsAsync((UserFollow?)null);
        repository
            .Setup(r => r.AddFollowAsync(followerId, target.Id, followerId, Now.UtcDateTime, It.IsAny<CancellationToken>()))
            .ReturnsAsync(follow);
        var publisher = new Mock<INotificationPublisher>();
        var service = Service(repository, publisher);

        // Act
        var outcome = await service.FollowAsync(followerId, target.Id, CancellationToken.None);

        // Assert
        outcome.ShouldBe(FollowUserOutcome.Success);
        publisher.Verify(p => p.PublishAsync(It.Is<NotificationRequest>(request =>
            request.Type == NotificationType.UserFollowed
            && request.RecipientUserId == target.Id
            && request.ActorUserId == followerId
            && request.DedupeKey == $"follow:{follow.Id}"), It.IsAny<CancellationToken>()), Times.Once);
        repository.Verify(r => r.SaveChangesAsync(It.IsAny<CancellationToken>()), Times.Once);
    }

    private static FollowUserService Service(Mock<IFollowUserRepository> repository, Mock<INotificationPublisher> publisher)
    {
        var time = new Mock<TimeProvider>();
        time.Setup(t => t.GetUtcNow()).Returns(Now);
        return new FollowUserService(repository.Object, publisher.Object, time.Object);
    }

    private static User Target() => new()
    {
        Id = Guid.NewGuid(),
        Email = "target@test.com",
        Username = "target",
        Salt = "salt",
        PasswordHash = "hash",
        IsProfilePublic = true,
        IsBanned = false
    };

    private static Mock<IFollowUserRepository> TargetRepository(User target)
    {
        var repository = new Mock<IFollowUserRepository>();
        repository
            .Setup(r => r.GetActiveTargetUserAsync(target.Id, It.IsAny<CancellationToken>()))
            .ReturnsAsync(target);
        return repository;
    }
}
