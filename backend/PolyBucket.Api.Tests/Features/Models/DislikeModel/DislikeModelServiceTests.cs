using System;
using System.Security.Claims;
using System.Threading;
using System.Threading.Tasks;
using Microsoft.Extensions.Logging;
using Moq;
using PolyBucket.Api.Features.ACL.Services;
using PolyBucket.Api.Features.Models.DislikeModel.Domain;
using PolyBucket.Api.Features.Models.DislikeModel.Repository;
using PolyBucket.Api.Features.Models.LikeModel.Domain;
using PolyBucket.Database.Entities.ACL;
using PolyBucket.Database.Entities.Models;
using PolyBucket.Database.Entities.Models.Enums;
using Shouldly;
using Xunit;

namespace PolyBucket.Api.Tests.Features.Models.DislikeModel;

public class DislikeModelServiceTests
{
    private readonly Mock<IDislikeModelRepository> _repository = new();
    private readonly Mock<IPermissionService> _permissions = new();
    private readonly DislikeModelService _service;

    public DislikeModelServiceTests()
    {
        _repository.Setup(r => r.IsReactionsEnabledAsync(It.IsAny<CancellationToken>())).ReturnsAsync(true);
        _service = new DislikeModelService(
            _repository.Object,
            _permissions.Object,
            new Mock<ILogger<DislikeModelService>>().Object);
    }

    [Fact(DisplayName = "When the caller has no user id, dislike returns Unauthorized.")]
    public async Task Dislike_MissingUser_ReturnsUnauthorized()
    {
        // Arrange
        var user = new ClaimsPrincipal(new ClaimsIdentity());

        // Act
        var outcome = await _service.DislikeAsync(Guid.NewGuid(), user, CancellationToken.None);

        // Assert
        outcome.Change.ShouldBe(ModelReactionChange.Unauthorized);
        _repository.Verify(r => r.IsReactionsEnabledAsync(It.IsAny<CancellationToken>()), Times.Never);
    }

    [Fact(DisplayName = "When reactions are disabled, dislike returns Disabled and does not write a row.")]
    public async Task Dislike_ReactionsDisabled_ReturnsDisabled()
    {
        // Arrange
        _repository.Setup(r => r.IsReactionsEnabledAsync(It.IsAny<CancellationToken>())).ReturnsAsync(false);

        // Act
        var outcome = await _service.DislikeAsync(Guid.NewGuid(), User(Guid.NewGuid()), CancellationToken.None);

        // Assert
        outcome.Change.ShouldBe(ModelReactionChange.Disabled);
        _repository.Verify(r => r.GetModelByIdAsync(It.IsAny<Guid>(), It.IsAny<CancellationToken>()), Times.Never);
        _repository.Verify(r => r.TryAddAsync(It.IsAny<Guid>(), It.IsAny<Guid>(), It.IsAny<ModelReactionType>(), It.IsAny<CancellationToken>()), Times.Never);
    }

    [Fact(DisplayName = "When the model does not exist, dislike returns NotFound.")]
    public async Task Dislike_MissingModel_ReturnsNotFound()
    {
        // Arrange
        var modelId = Guid.NewGuid();
        _repository.Setup(r => r.GetModelByIdAsync(modelId, It.IsAny<CancellationToken>())).ReturnsAsync((Model?)null);

        // Act
        var outcome = await _service.DislikeAsync(modelId, User(Guid.NewGuid()), CancellationToken.None);

        // Assert
        outcome.Change.ShouldBe(ModelReactionChange.NotFound);
    }

    [Fact(DisplayName = "When the author dislikes their own model, dislike returns Forbidden.")]
    public async Task Dislike_Author_ReturnsForbidden()
    {
        // Arrange
        var userId = Guid.NewGuid();
        var model = PublicModel(userId);
        _repository.Setup(r => r.GetModelByIdAsync(model.Id, It.IsAny<CancellationToken>())).ReturnsAsync(model);

        // Act
        var outcome = await _service.DislikeAsync(model.Id, User(userId), CancellationToken.None);

        // Assert
        outcome.Change.ShouldBe(ModelReactionChange.Forbidden);
        _repository.Verify(r => r.TryAddAsync(It.IsAny<Guid>(), It.IsAny<Guid>(), It.IsAny<ModelReactionType>(), It.IsAny<CancellationToken>()), Times.Never);
    }

    [Fact(DisplayName = "When a public model has no reaction, the first dislike is Applied.")]
    public async Task Dislike_PublicFirstReaction_ReturnsApplied()
    {
        // Arrange
        var userId = Guid.NewGuid();
        var model = PublicModel(Guid.NewGuid());
        GivenModel(model);
        _repository.SetupSequence(r => r.GetUserReactionAsync(model.Id, userId, It.IsAny<CancellationToken>()))
            .ReturnsAsync((ModelReactionType?)null)
            .ReturnsAsync(ModelReactionType.Dislike);
        _repository.Setup(r => r.TryAddAsync(model.Id, userId, ModelReactionType.Dislike, It.IsAny<CancellationToken>())).ReturnsAsync(true);
        _repository.Setup(r => r.GetCountsAsync(model.Id, It.IsAny<CancellationToken>())).ReturnsAsync((0, 1));

        // Act
        var outcome = await _service.DislikeAsync(model.Id, User(userId), CancellationToken.None);

        // Assert
        outcome.Change.ShouldBe(ModelReactionChange.Applied);
        outcome.Dislikes.ShouldBe(1);
        outcome.UserReaction.ShouldBe(ModelReactionType.Dislike);
    }

    [Fact(DisplayName = "When the caller already dislikes the model, dislike returns Unchanged.")]
    public async Task Dislike_SameReaction_ReturnsUnchanged()
    {
        // Arrange
        var userId = Guid.NewGuid();
        var model = PublicModel(Guid.NewGuid());
        GivenModel(model);
        _repository.Setup(r => r.GetUserReactionAsync(model.Id, userId, It.IsAny<CancellationToken>())).ReturnsAsync(ModelReactionType.Dislike);
        _repository.Setup(r => r.GetCountsAsync(model.Id, It.IsAny<CancellationToken>())).ReturnsAsync((1, 2));

        // Act
        var outcome = await _service.DislikeAsync(model.Id, User(userId), CancellationToken.None);

        // Assert
        outcome.Change.ShouldBe(ModelReactionChange.Unchanged);
        outcome.Dislikes.ShouldBe(2);
        _repository.Verify(r => r.TryAddAsync(It.IsAny<Guid>(), It.IsAny<Guid>(), It.IsAny<ModelReactionType>(), It.IsAny<CancellationToken>()), Times.Never);
        _repository.Verify(r => r.TrySwitchAsync(It.IsAny<Guid>(), It.IsAny<Guid>(), It.IsAny<ModelReactionType>(), It.IsAny<ModelReactionType>(), It.IsAny<CancellationToken>()), Times.Never);
    }

    [Fact(DisplayName = "When the caller has a like, dislike switches the reaction.")]
    public async Task Dislike_SwitchFromLike_ReturnsApplied()
    {
        // Arrange
        var userId = Guid.NewGuid();
        var model = PublicModel(Guid.NewGuid());
        GivenModel(model);
        _repository.SetupSequence(r => r.GetUserReactionAsync(model.Id, userId, It.IsAny<CancellationToken>()))
            .ReturnsAsync(ModelReactionType.Like)
            .ReturnsAsync(ModelReactionType.Dislike);
        _repository
            .Setup(r => r.TrySwitchAsync(model.Id, userId, ModelReactionType.Like, ModelReactionType.Dislike, It.IsAny<CancellationToken>()))
            .ReturnsAsync(true);
        _repository.Setup(r => r.GetCountsAsync(model.Id, It.IsAny<CancellationToken>())).ReturnsAsync((0, 1));

        // Act
        var outcome = await _service.DislikeAsync(model.Id, User(userId), CancellationToken.None);

        // Assert
        outcome.Change.ShouldBe(ModelReactionChange.Applied);
        outcome.UserReaction.ShouldBe(ModelReactionType.Dislike);
    }

    [Fact(DisplayName = "When a stranger dislikes a private model, dislike returns Unauthorized.")]
    public async Task Dislike_PrivateStranger_ReturnsUnauthorized()
    {
        // Arrange
        var userId = Guid.NewGuid();
        var model = PublicModel(Guid.NewGuid());
        model.Privacy = PrivacySettings.Private;
        GivenModel(model);
        GivenStranger(userId);

        // Act
        var outcome = await _service.DislikeAsync(model.Id, User(userId), CancellationToken.None);

        // Assert
        outcome.Change.ShouldBe(ModelReactionChange.Unauthorized);
        _repository.Verify(r => r.TryAddAsync(It.IsAny<Guid>(), It.IsAny<Guid>(), It.IsAny<ModelReactionType>(), It.IsAny<CancellationToken>()), Times.Never);
    }

    [Fact(DisplayName = "When a signed-in stranger dislikes an unlisted model, dislike is Applied.")]
    public async Task Dislike_UnlistedStranger_ReturnsApplied()
    {
        // Arrange
        var userId = Guid.NewGuid();
        var model = PublicModel(Guid.NewGuid());
        model.Privacy = PrivacySettings.Unlisted;
        GivenModel(model);
        GivenStranger(userId);
        _repository.SetupSequence(r => r.GetUserReactionAsync(model.Id, userId, It.IsAny<CancellationToken>()))
            .ReturnsAsync((ModelReactionType?)null)
            .ReturnsAsync(ModelReactionType.Dislike);
        _repository.Setup(r => r.TryAddAsync(model.Id, userId, ModelReactionType.Dislike, It.IsAny<CancellationToken>())).ReturnsAsync(true);
        _repository.Setup(r => r.GetCountsAsync(model.Id, It.IsAny<CancellationToken>())).ReturnsAsync((0, 1));

        // Act
        var outcome = await _service.DislikeAsync(model.Id, User(userId), CancellationToken.None);

        // Assert
        outcome.Change.ShouldBe(ModelReactionChange.Applied);
    }

    [Fact(DisplayName = "When an admin dislikes a private model, dislike is Applied.")]
    public async Task Dislike_PrivateAdmin_ReturnsApplied()
    {
        // Arrange
        var userId = Guid.NewGuid();
        var model = PublicModel(Guid.NewGuid());
        model.Privacy = PrivacySettings.Private;
        GivenModel(model);
        _permissions.Setup(p => p.IsAdminAsync(userId)).ReturnsAsync(true);
        _permissions.Setup(p => p.GetUserRoleAsync(userId)).ReturnsAsync((Role?)null);
        _repository.SetupSequence(r => r.GetUserReactionAsync(model.Id, userId, It.IsAny<CancellationToken>()))
            .ReturnsAsync((ModelReactionType?)null)
            .ReturnsAsync(ModelReactionType.Dislike);
        _repository.Setup(r => r.TryAddAsync(model.Id, userId, ModelReactionType.Dislike, It.IsAny<CancellationToken>())).ReturnsAsync(true);
        _repository.Setup(r => r.GetCountsAsync(model.Id, It.IsAny<CancellationToken>())).ReturnsAsync((0, 1));

        // Act
        var outcome = await _service.DislikeAsync(model.Id, User(userId), CancellationToken.None);

        // Assert
        outcome.Change.ShouldBe(ModelReactionChange.Applied);
    }

    [Fact(DisplayName = "When a moderator dislikes a private model, dislike is Applied.")]
    public async Task Dislike_PrivateModerator_ReturnsApplied()
    {
        // Arrange
        var userId = Guid.NewGuid();
        var model = PublicModel(Guid.NewGuid());
        model.Privacy = PrivacySettings.Private;
        GivenModel(model);
        _permissions.Setup(p => p.IsAdminAsync(userId)).ReturnsAsync(false);
        _permissions.Setup(p => p.GetUserRoleAsync(userId)).ReturnsAsync(new Role { Name = "Moderator" });
        _repository.SetupSequence(r => r.GetUserReactionAsync(model.Id, userId, It.IsAny<CancellationToken>()))
            .ReturnsAsync((ModelReactionType?)null)
            .ReturnsAsync(ModelReactionType.Dislike);
        _repository.Setup(r => r.TryAddAsync(model.Id, userId, ModelReactionType.Dislike, It.IsAny<CancellationToken>())).ReturnsAsync(true);
        _repository.Setup(r => r.GetCountsAsync(model.Id, It.IsAny<CancellationToken>())).ReturnsAsync((0, 1));

        // Act
        var outcome = await _service.DislikeAsync(model.Id, User(userId), CancellationToken.None);

        // Assert
        outcome.Change.ShouldBe(ModelReactionChange.Applied);
    }

    private void GivenModel(Model model)
    {
        _repository.Setup(r => r.GetModelByIdAsync(model.Id, It.IsAny<CancellationToken>())).ReturnsAsync(model);
    }

    private void GivenStranger(Guid userId)
    {
        _permissions.Setup(p => p.IsAdminAsync(userId)).ReturnsAsync(false);
        _permissions.Setup(p => p.GetUserRoleAsync(userId)).ReturnsAsync(new Role { Name = "User" });
    }

    private static Model PublicModel(Guid authorId) => new()
    {
        Id = Guid.NewGuid(),
        AuthorId = authorId,
        Name = "Benchy",
        Privacy = PrivacySettings.Public
    };

    private static ClaimsPrincipal User(Guid userId) =>
        new(new ClaimsIdentity([new Claim(ClaimTypes.NameIdentifier, userId.ToString())], "test"));
}
