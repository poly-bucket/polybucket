using System;
using System.Security.Claims;
using System.Threading;
using System.Threading.Tasks;
using Moq;
using PolyBucket.Api.Features.Models.LikeModel.Domain;
using PolyBucket.Api.Features.Models.RemoveModelDislike.Domain;
using PolyBucket.Api.Features.Models.RemoveModelDislike.Repository;
using PolyBucket.Database.Entities.Models;
using PolyBucket.Database.Entities.Models.Enums;
using Shouldly;
using Xunit;

namespace PolyBucket.Api.Tests.Features.Models.RemoveModelDislike;

public class RemoveModelDislikeServiceTests
{
    private readonly Mock<IRemoveModelDislikeRepository> _repository = new();
    private readonly RemoveModelDislikeService _service;

    public RemoveModelDislikeServiceTests()
    {
        _service = new RemoveModelDislikeService(_repository.Object);
    }

    [Fact(DisplayName = "When the caller has no user id, remove dislike returns Unauthorized.")]
    public async Task RemoveDislike_MissingUser_ReturnsUnauthorized()
    {
        // Arrange
        var user = new ClaimsPrincipal(new ClaimsIdentity());

        // Act
        var outcome = await _service.RemoveDislikeAsync(Guid.NewGuid(), user, CancellationToken.None);

        // Assert
        outcome.Change.ShouldBe(ModelReactionChange.Unauthorized);
        _repository.Verify(r => r.GetModelByIdAsync(It.IsAny<Guid>(), It.IsAny<CancellationToken>()), Times.Never);
    }

    [Fact(DisplayName = "When the model does not exist, remove dislike returns NotFound.")]
    public async Task RemoveDislike_MissingModel_ReturnsNotFound()
    {
        // Arrange
        var modelId = Guid.NewGuid();
        _repository.Setup(r => r.GetModelByIdAsync(modelId, It.IsAny<CancellationToken>())).ReturnsAsync((Model?)null);

        // Act
        var outcome = await _service.RemoveDislikeAsync(modelId, User(Guid.NewGuid()), CancellationToken.None);

        // Assert
        outcome.Change.ShouldBe(ModelReactionChange.NotFound);
    }

    [Fact(DisplayName = "When the author removes a dislike from their own model, remove dislike returns Forbidden.")]
    public async Task RemoveDislike_Author_ReturnsForbidden()
    {
        // Arrange
        var userId = Guid.NewGuid();
        var model = ModelFor(userId);
        _repository.Setup(r => r.GetModelByIdAsync(model.Id, It.IsAny<CancellationToken>())).ReturnsAsync(model);

        // Act
        var outcome = await _service.RemoveDislikeAsync(model.Id, User(userId), CancellationToken.None);

        // Assert
        outcome.Change.ShouldBe(ModelReactionChange.Forbidden);
        _repository.Verify(r => r.TryRemoveAsync(It.IsAny<Guid>(), It.IsAny<Guid>(), It.IsAny<ModelReactionType>(), It.IsAny<CancellationToken>()), Times.Never);
    }

    [Fact(DisplayName = "When the caller has no dislike, remove dislike returns Unchanged and does not delete a row.")]
    public async Task RemoveDislike_NoDislike_ReturnsUnchanged()
    {
        // Arrange
        var userId = Guid.NewGuid();
        var model = ModelFor(Guid.NewGuid());
        GivenModel(model);
        _repository.Setup(r => r.GetUserReactionAsync(model.Id, userId, It.IsAny<CancellationToken>())).ReturnsAsync((ModelReactionType?)null);
        GivenCounts(model.Id, userId, 0, 0, null);

        // Act
        var outcome = await _service.RemoveDislikeAsync(model.Id, User(userId), CancellationToken.None);

        // Assert
        outcome.Change.ShouldBe(ModelReactionChange.Unchanged);
        outcome.Dislikes.ShouldBe(0);
        _repository.Verify(r => r.TryRemoveAsync(It.IsAny<Guid>(), It.IsAny<Guid>(), It.IsAny<ModelReactionType>(), It.IsAny<CancellationToken>()), Times.Never);
    }

    [Fact(DisplayName = "When the caller has a dislike, remove dislike removes that dislike.")]
    public async Task RemoveDislike_ExistingDislike_ReturnsApplied()
    {
        // Arrange
        var userId = Guid.NewGuid();
        var model = ModelFor(Guid.NewGuid());
        GivenModel(model);
        _repository.SetupSequence(r => r.GetUserReactionAsync(model.Id, userId, It.IsAny<CancellationToken>()))
            .ReturnsAsync(ModelReactionType.Dislike)
            .ReturnsAsync((ModelReactionType?)null);
        _repository
            .Setup(r => r.TryRemoveAsync(model.Id, userId, ModelReactionType.Dislike, It.IsAny<CancellationToken>()))
            .ReturnsAsync(true);
        _repository.Setup(r => r.GetCountsAsync(model.Id, It.IsAny<CancellationToken>())).ReturnsAsync((2, 0));

        // Act
        var outcome = await _service.RemoveDislikeAsync(model.Id, User(userId), CancellationToken.None);

        // Assert
        outcome.Change.ShouldBe(ModelReactionChange.Applied);
        outcome.Likes.ShouldBe(2);
        outcome.Dislikes.ShouldBe(0);
        outcome.UserReaction.ShouldBeNull();
    }

    [Fact(DisplayName = "When the caller has a like, remove dislike leaves that like in place.")]
    public async Task RemoveDislike_ExistingLike_LeavesLike()
    {
        // Arrange
        var userId = Guid.NewGuid();
        var model = ModelFor(Guid.NewGuid());
        GivenModel(model);
        _repository.Setup(r => r.GetUserReactionAsync(model.Id, userId, It.IsAny<CancellationToken>())).ReturnsAsync(ModelReactionType.Like);
        GivenCounts(model.Id, userId, 4, 1, ModelReactionType.Like);

        // Act
        var outcome = await _service.RemoveDislikeAsync(model.Id, User(userId), CancellationToken.None);

        // Assert
        outcome.Change.ShouldBe(ModelReactionChange.Unchanged);
        outcome.UserReaction.ShouldBe(ModelReactionType.Like);
        _repository.Verify(r => r.TryRemoveAsync(It.IsAny<Guid>(), It.IsAny<Guid>(), It.IsAny<ModelReactionType>(), It.IsAny<CancellationToken>()), Times.Never);
    }

    [Fact(DisplayName = "When the dislike was already removed, a second remove returns Unchanged.")]
    public async Task RemoveDislike_SecondRemove_ReturnsUnchanged()
    {
        // Arrange
        var userId = Guid.NewGuid();
        var model = ModelFor(Guid.NewGuid());
        GivenModel(model);
        _repository.Setup(r => r.GetUserReactionAsync(model.Id, userId, It.IsAny<CancellationToken>())).ReturnsAsync((ModelReactionType?)null);
        GivenCounts(model.Id, userId, 1, 0, null);

        // Act
        var outcome = await _service.RemoveDislikeAsync(model.Id, User(userId), CancellationToken.None);

        // Assert
        outcome.Change.ShouldBe(ModelReactionChange.Unchanged);
        _repository.Verify(r => r.TryRemoveAsync(It.IsAny<Guid>(), It.IsAny<Guid>(), It.IsAny<ModelReactionType>(), It.IsAny<CancellationToken>()), Times.Never);
    }

    private void GivenModel(Model model)
    {
        _repository.Setup(r => r.GetModelByIdAsync(model.Id, It.IsAny<CancellationToken>())).ReturnsAsync(model);
    }

    private void GivenCounts(Guid modelId, Guid userId, int likes, int dislikes, ModelReactionType? reaction)
    {
        _repository.Setup(r => r.GetCountsAsync(modelId, It.IsAny<CancellationToken>())).ReturnsAsync((likes, dislikes));
        _repository.Setup(r => r.GetUserReactionAsync(modelId, userId, It.IsAny<CancellationToken>())).ReturnsAsync(reaction);
    }

    private static Model ModelFor(Guid authorId) => new()
    {
        Id = Guid.NewGuid(),
        AuthorId = authorId,
        Name = "Benchy"
    };

    private static ClaimsPrincipal User(Guid userId) =>
        new(new ClaimsIdentity([new Claim(ClaimTypes.NameIdentifier, userId.ToString())], "test"));
}
