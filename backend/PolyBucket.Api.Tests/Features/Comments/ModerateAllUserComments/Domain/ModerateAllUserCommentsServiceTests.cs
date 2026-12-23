using System;
using System.Threading;
using System.Threading.Tasks;
using Moq;
using PolyBucket.Api.Features.Comments.ModerateAllUserComments.Domain;
using PolyBucket.Api.Features.Comments.ModerateAllUserComments.Repository;
using Shouldly;
using Xunit;

namespace PolyBucket.Api.Tests.Features.Comments.ModerateAllUserComments.Domain;

public class ModerateAllUserCommentsServiceTests
{
    private readonly Mock<IModerateAllUserCommentsRepository> _repository = new();

    [Fact(DisplayName = "When moderation runs, the repository receives the target user, moderator, reason, and cancellation token.")]
    public async Task ModerateAllAsync_ForwardsToRepository()
    {
        // Arrange
        var targetUserId = Guid.NewGuid();
        var moderatorId = Guid.NewGuid();
        const string reason = "spam";
        var token = new CancellationTokenSource().Token;
        _repository.Setup(r => r.ModerateAllCommentsForUserAsync(targetUserId, moderatorId, reason, token))
            .ReturnsAsync(true);
        var service = new ModerateAllUserCommentsService(_repository.Object);

        // Act
        var result = await service.ModerateAllAsync(targetUserId, moderatorId, reason, token);

        // Assert
        result.ShouldBeTrue();
        _repository.Verify(
            r => r.ModerateAllCommentsForUserAsync(targetUserId, moderatorId, reason, token),
            Times.Once);
    }
}