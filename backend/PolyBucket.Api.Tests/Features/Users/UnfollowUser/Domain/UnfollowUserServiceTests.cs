using Moq;
using PolyBucket.Api.Features.Users.UnfollowUser.Domain;
using PolyBucket.Api.Features.Users.UnfollowUser.Repository;
using Shouldly;
using Xunit;

namespace PolyBucket.Api.Tests.Features.Users.UnfollowUser.Domain;

public class UnfollowUserServiceTests
{
    [Fact(DisplayName = "When a user unfollows, the service passes the follower, target, actor, and current time.")]
    public async Task Unfollow_PassesIdsAndTime()
    {
        // Arrange
        var followerId = Guid.NewGuid();
        var targetId = Guid.NewGuid();
        var now = new DateTimeOffset(2026, 4, 5, 6, 7, 8, TimeSpan.Zero);
        var repository = new Mock<IUnfollowUserRepository>();
        var time = new Mock<TimeProvider>();
        time.Setup(provider => provider.GetUtcNow()).Returns(now);
        var service = new UnfollowUserService(repository.Object, time.Object);

        // Act
        await service.UnfollowAsync(followerId, targetId, CancellationToken.None);

        // Assert
        repository.Verify(r => r.SoftDeleteActiveFollowAsync(
            followerId,
            targetId,
            followerId,
            now.UtcDateTime,
            It.IsAny<CancellationToken>()), Times.Once);
    }
}
