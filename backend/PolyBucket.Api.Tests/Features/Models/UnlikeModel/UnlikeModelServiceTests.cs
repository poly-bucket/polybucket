using System;
using System.Security.Claims;
using System.Threading;
using System.Threading.Tasks;
using Moq;
using PolyBucket.Api.Features.Models.LikeModel.Domain;
using PolyBucket.Api.Features.Models.UnlikeModel.Domain;
using PolyBucket.Api.Features.Models.UnlikeModel.Repository;
using PolyBucket.Database.Entities.Models;
using PolyBucket.Database.Entities.Models.Enums;
using Shouldly;
using Xunit;

namespace PolyBucket.Api.Tests.Features.Models.UnlikeModel;

public class UnlikeModelServiceTests
{
    private readonly Mock<IUnlikeModelRepository> _repository = new();
    private readonly UnlikeModelService _service;

    public UnlikeModelServiceTests()
    {
        _service = new UnlikeModelService(_repository.Object);
    }

    [Fact(DisplayName = "When the caller has no user id, unlike returns Unauthorized.")]
    public async Task Unlike_MissingUser_ReturnsUnauthorized()
    {
        // Arrange
        var user = new ClaimsPrincipal(new ClaimsIdentity());

        // Act
        var outcome = await _service.UnlikeAsync(Guid.NewGuid(), user, CancellationToken.None);

        // Assert
        outcome.Change.ShouldBe(ModelReactionChange.Unauthorized);
        _repository.Verify(r => r.GetModelByIdAsync(It.IsAny<Guid>(), It.IsAny<CancellationToken>()), Times.Never);
    }

    [Fact(DisplayName = "When the model does not exist, unlike returns NotFound.")]
    public async Task Unlike_MissingModel_ReturnsNotFound()
    {
        // Arrange
        var modelId = Guid.NewGuid();
        _repository.Setup(r => r.GetModelByIdAsync(modelId, It.IsAny<CancellationToken>())).ReturnsAsync((Model?)null);

        // Act
        var outcome = await _service.UnlikeAsync(modelId, User(Guid.NewGuid()), CancellationToken.None);

        // Assert
        outcome.Change.ShouldBe(ModelReactionChange.NotFound);
    }

    [Fact(DisplayName = "When the author unlikes their own model, unlike returns Forbidden.")]
    public async Task Unlike_Author_ReturnsForbidden()
    {
        // Arrange
        var userId = Guid.NewGuid();
        var model = ModelFor(userId);
        _repository.Setup(r => r.GetModelByIdAsync(model.Id, It.IsAny<CancellationToken>())).ReturnsAsync(model);

        // Act
        var outcome = await _service.UnlikeAsync(model.Id, User(userId), CancellationToken.None);

        // Assert
        outcome.Change.ShouldBe(ModelReactionChange.Forbidden);
        _repository.Verify(r => r.TryRemoveAsync(It.IsAny<Guid>(), It.IsAny<Guid>(), It.IsAny<ModelReactionType>(), It.IsAny<CancellationToken>()), Times.Never);
    }

    [Fact(DisplayName = "When the caller has no like, unlike returns Unchanged and does not delete a row.")]
    public async Task Unlike_NoLike_ReturnsUnchanged()
    {
        // Arrange
        var userId = Guid.NewGuid();
        var model = ModelFor(Guid.NewGuid());
        GivenModel(model);
        _repository.Setup(r => r.GetUserReactionAsync(model.Id, userId, It.IsAny<CancellationToken>())).ReturnsAsync((ModelReactionType?)null);
        GivenCounts(model.Id, userId, 0, 0, null);

        // Act
        var outcome = await _service.UnlikeAsync(model.Id, User(userId), CancellationToken.None);

        // Assert
        outcome.Change.ShouldBe(ModelReactionChange.Unchanged);
        outcome.Likes.ShouldBe(0);
        _repository.Verify(r => r.TryRemoveAsync(It.IsAny<Guid>(), It.IsAny<Guid>(), It.IsAny<ModelReactionType>(), It.IsAny<CancellationToken>()), Times.Never);
    }

    [Fact(DisplayName = "When the caller has a like, unlike removes that like.")]
    public async Task Unlike_ExistingLike_ReturnsApplied()
    {
        // Arrange
        var userId = Guid.NewGuid();
        var model = ModelFor(Guid.NewGuid());
        GivenModel(model);
        _repository.SetupSequence(r => r.GetUserReactionAsync(model.Id, userId, It.IsAny<CancellationToken>()))
            .ReturnsAsync(ModelReactionType.Like)
            .ReturnsAsync((ModelReactionType?)null);
        _repository
            .Setup(r => r.TryRemoveAsync(model.Id, userId, ModelReactionType.Like, It.IsAny<CancellationToken>()))
            .ReturnsAsync(true);
        _repository.Setup(r => r.GetCountsAsync(model.Id, It.IsAny<CancellationToken>())).ReturnsAsync((0, 1));

        // Act
        var outcome = await _service.UnlikeAsync(model.Id, User(userId), CancellationToken.None);

        // Assert
        outcome.Change.ShouldBe(ModelReactionChange.Applied);
        outcome.Likes.ShouldBe(0);
        outcome.Dislikes.ShouldBe(1);
        outcome.UserReaction.ShouldBeNull();
    }

    [Fact(DisplayName = "When the caller has a dislike, unlike leaves that dislike in place.")]
    public async Task Unlike_ExistingDislike_LeavesDislike()
    {
        // Arrange
        var userId = Guid.NewGuid();
        var model = ModelFor(Guid.NewGuid());
        GivenModel(model);
        _repository.Setup(r => r.GetUserReactionAsync(model.Id, userId, It.IsAny<CancellationToken>())).ReturnsAsync(ModelReactionType.Dislike);
        GivenCounts(model.Id, userId, 2, 3, ModelReactionType.Dislike);

        // Act
        var outcome = await _service.UnlikeAsync(model.Id, User(userId), CancellationToken.None);

        // Assert
        outcome.Change.ShouldBe(ModelReactionChange.Unchanged);
        outcome.UserReaction.ShouldBe(ModelReactionType.Dislike);
        _repository.Verify(r => r.TryRemoveAsync(It.IsAny<Guid>(), It.IsAny<Guid>(), It.IsAny<ModelReactionType>(), It.IsAny<CancellationToken>()), Times.Never);
    }

    [Fact(DisplayName = "When the like was already removed, a second unlike returns Unchanged.")]
    public async Task Unlike_SecondRemove_ReturnsUnchanged()
    {
        // Arrange
        var userId = Guid.NewGuid();
        var model = ModelFor(Guid.NewGuid());
        GivenModel(model);
        _repository.Setup(r => r.GetUserReactionAsync(model.Id, userId, It.IsAny<CancellationToken>())).ReturnsAsync((ModelReactionType?)null);
        GivenCounts(model.Id, userId, 0, 0, null);

        // Act
        var outcome = await _service.UnlikeAsync(model.Id, User(userId), CancellationToken.None);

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
