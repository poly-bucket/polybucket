using System;
using System.Security.Claims;
using System.Threading;
using System.Threading.Tasks;
using Microsoft.Extensions.Logging;
using Moq;
using PolyBucket.Api.Features.ACL.Services;
using PolyBucket.Api.Features.Models.LikeModel.Domain;
using PolyBucket.Api.Features.Models.LikeModel.Repository;
using PolyBucket.Api.Features.Notifications.Domain;
using PolyBucket.Database.Entities.ACL;
using PolyBucket.Database.Entities.Models;
using PolyBucket.Database.Entities.Models.Enums;
using Shouldly;
using Xunit;

namespace PolyBucket.Api.Tests.Features.Models.LikeModel;

public class LikeModelServiceTests
{
    private readonly Mock<ILikeModelRepository> _repository = new();
    private readonly Mock<IPermissionService> _permissions = new();
    private readonly Mock<INotificationPublisher> _notifications = new();
    private readonly LikeModelService _service;

    public LikeModelServiceTests()
    {
        _repository.Setup(r => r.IsReactionsEnabledAsync(It.IsAny<CancellationToken>())).ReturnsAsync(true);
        _notifications
            .Setup(n => n.PublishAsync(It.IsAny<NotificationRequest>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync(true);
        _service = new LikeModelService(
            _repository.Object,
            _permissions.Object,
            _notifications.Object,
            new Mock<ILogger<LikeModelService>>().Object);
    }

    [Fact(DisplayName = "When the caller has no user id, like returns Unauthorized.")]
    public async Task Like_MissingUser_ReturnsUnauthorized()
    {
        // Arrange
        var user = new ClaimsPrincipal(new ClaimsIdentity());

        // Act
        var outcome = await _service.LikeAsync(Guid.NewGuid(), user, CancellationToken.None);

        // Assert
        outcome.Change.ShouldBe(ModelReactionChange.Unauthorized);
        _repository.Verify(r => r.IsReactionsEnabledAsync(It.IsAny<CancellationToken>()), Times.Never);
    }

    [Fact(DisplayName = "When reactions are disabled, like returns Disabled and does not write a row.")]
    public async Task Like_ReactionsDisabled_ReturnsDisabled()
    {
        // Arrange
        var userId = Guid.NewGuid();
        _repository.Setup(r => r.IsReactionsEnabledAsync(It.IsAny<CancellationToken>())).ReturnsAsync(false);

        // Act
        var outcome = await _service.LikeAsync(Guid.NewGuid(), User(userId), CancellationToken.None);

        // Assert
        outcome.Change.ShouldBe(ModelReactionChange.Disabled);
        _repository.Verify(r => r.GetModelByIdAsync(It.IsAny<Guid>(), It.IsAny<CancellationToken>()), Times.Never);
        _repository.Verify(r => r.TryAddAsync(It.IsAny<Guid>(), It.IsAny<Guid>(), It.IsAny<ModelReactionType>(), It.IsAny<CancellationToken>()), Times.Never);
    }

    [Fact(DisplayName = "When the model does not exist, like returns NotFound.")]
    public async Task Like_MissingModel_ReturnsNotFound()
    {
        // Arrange
        var modelId = Guid.NewGuid();
        _repository.Setup(r => r.GetModelByIdAsync(modelId, It.IsAny<CancellationToken>())).ReturnsAsync((Model?)null);

        // Act
        var outcome = await _service.LikeAsync(modelId, User(Guid.NewGuid()), CancellationToken.None);

        // Assert
        outcome.Change.ShouldBe(ModelReactionChange.NotFound);
    }

    [Fact(DisplayName = "When the author likes their own model, like returns Forbidden.")]
    public async Task Like_Author_ReturnsForbidden()
    {
        // Arrange
        var userId = Guid.NewGuid();
        var model = PublicModel(userId);
        _repository.Setup(r => r.GetModelByIdAsync(model.Id, It.IsAny<CancellationToken>())).ReturnsAsync(model);

        // Act
        var outcome = await _service.LikeAsync(model.Id, User(userId), CancellationToken.None);

        // Assert
        outcome.Change.ShouldBe(ModelReactionChange.Forbidden);
        _repository.Verify(r => r.TryAddAsync(It.IsAny<Guid>(), It.IsAny<Guid>(), It.IsAny<ModelReactionType>(), It.IsAny<CancellationToken>()), Times.Never);
    }

    [Fact(DisplayName = "When a public model has no reaction, the first like is Applied.")]
    public async Task Like_PublicFirstReaction_ReturnsApplied()
    {
        // Arrange
        var userId = Guid.NewGuid();
        var model = PublicModel(Guid.NewGuid());
        GivenModel(model);
        _repository.SetupSequence(r => r.GetUserReactionAsync(model.Id, userId, It.IsAny<CancellationToken>()))
            .ReturnsAsync((ModelReactionType?)null)
            .ReturnsAsync(ModelReactionType.Like);
        _repository.Setup(r => r.TryAddAsync(model.Id, userId, ModelReactionType.Like, It.IsAny<CancellationToken>())).ReturnsAsync(true);
        _repository.Setup(r => r.GetCountsAsync(model.Id, It.IsAny<CancellationToken>())).ReturnsAsync((1, 0));

        // Act
        var outcome = await _service.LikeAsync(model.Id, User(userId), CancellationToken.None);

        // Assert
        outcome.Change.ShouldBe(ModelReactionChange.Applied);
        outcome.Likes.ShouldBe(1);
        outcome.Dislikes.ShouldBe(0);
        outcome.UserReaction.ShouldBe(ModelReactionType.Like);
    }

    [Fact(DisplayName = "When the caller already likes the model, like returns Unchanged.")]
    public async Task Like_SameReaction_ReturnsUnchanged()
    {
        // Arrange
        var userId = Guid.NewGuid();
        var model = PublicModel(Guid.NewGuid());
        GivenModel(model);
        _repository.Setup(r => r.GetUserReactionAsync(model.Id, userId, It.IsAny<CancellationToken>())).ReturnsAsync(ModelReactionType.Like);
        _repository.Setup(r => r.GetCountsAsync(model.Id, It.IsAny<CancellationToken>())).ReturnsAsync((4, 1));

        // Act
        var outcome = await _service.LikeAsync(model.Id, User(userId), CancellationToken.None);

        // Assert
        outcome.Change.ShouldBe(ModelReactionChange.Unchanged);
        outcome.Likes.ShouldBe(4);
        _repository.Verify(r => r.TryAddAsync(It.IsAny<Guid>(), It.IsAny<Guid>(), It.IsAny<ModelReactionType>(), It.IsAny<CancellationToken>()), Times.Never);
        _repository.Verify(r => r.TrySwitchAsync(It.IsAny<Guid>(), It.IsAny<Guid>(), It.IsAny<ModelReactionType>(), It.IsAny<ModelReactionType>(), It.IsAny<CancellationToken>()), Times.Never);
    }

    [Fact(DisplayName = "When the caller has a dislike, like switches the reaction.")]
    public async Task Like_SwitchFromDislike_ReturnsApplied()
    {
        // Arrange
        var userId = Guid.NewGuid();
        var model = PublicModel(Guid.NewGuid());
        GivenModel(model);
        _repository.SetupSequence(r => r.GetUserReactionAsync(model.Id, userId, It.IsAny<CancellationToken>()))
            .ReturnsAsync(ModelReactionType.Dislike)
            .ReturnsAsync(ModelReactionType.Like);
        _repository
            .Setup(r => r.TrySwitchAsync(model.Id, userId, ModelReactionType.Dislike, ModelReactionType.Like, It.IsAny<CancellationToken>()))
            .ReturnsAsync(true);
        _repository.Setup(r => r.GetCountsAsync(model.Id, It.IsAny<CancellationToken>())).ReturnsAsync((1, 0));

        // Act
        var outcome = await _service.LikeAsync(model.Id, User(userId), CancellationToken.None);

        // Assert
        outcome.Change.ShouldBe(ModelReactionChange.Applied);
        outcome.UserReaction.ShouldBe(ModelReactionType.Like);
    }

    [Fact(DisplayName = "When a stranger likes a private model, like returns Unauthorized.")]
    public async Task Like_PrivateStranger_ReturnsUnauthorized()
    {
        // Arrange
        var userId = Guid.NewGuid();
        var model = PublicModel(Guid.NewGuid());
        model.Privacy = PrivacySettings.Private;
        GivenModel(model);
        GivenStranger(userId);

        // Act
        var outcome = await _service.LikeAsync(model.Id, User(userId), CancellationToken.None);

        // Assert
        outcome.Change.ShouldBe(ModelReactionChange.Unauthorized);
        _repository.Verify(r => r.TryAddAsync(It.IsAny<Guid>(), It.IsAny<Guid>(), It.IsAny<ModelReactionType>(), It.IsAny<CancellationToken>()), Times.Never);
    }

    [Fact(DisplayName = "When a signed-in stranger likes an unlisted model, like is Applied.")]
    public async Task Like_UnlistedStranger_ReturnsApplied()
    {
        // Arrange
        var userId = Guid.NewGuid();
        var model = PublicModel(Guid.NewGuid());
        model.Privacy = PrivacySettings.Unlisted;
        GivenModel(model);
        GivenStranger(userId);
        _repository.SetupSequence(r => r.GetUserReactionAsync(model.Id, userId, It.IsAny<CancellationToken>()))
            .ReturnsAsync((ModelReactionType?)null)
            .ReturnsAsync(ModelReactionType.Like);
        _repository.Setup(r => r.TryAddAsync(model.Id, userId, ModelReactionType.Like, It.IsAny<CancellationToken>())).ReturnsAsync(true);
        _repository.Setup(r => r.GetCountsAsync(model.Id, It.IsAny<CancellationToken>())).ReturnsAsync((1, 0));

        // Act
        var outcome = await _service.LikeAsync(model.Id, User(userId), CancellationToken.None);

        // Assert
        outcome.Change.ShouldBe(ModelReactionChange.Applied);
    }

    [Fact(DisplayName = "When an admin likes a private model, like is Applied.")]
    public async Task Like_PrivateAdmin_ReturnsApplied()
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
            .ReturnsAsync(ModelReactionType.Like);
        _repository.Setup(r => r.TryAddAsync(model.Id, userId, ModelReactionType.Like, It.IsAny<CancellationToken>())).ReturnsAsync(true);
        _repository.Setup(r => r.GetCountsAsync(model.Id, It.IsAny<CancellationToken>())).ReturnsAsync((1, 0));

        // Act
        var outcome = await _service.LikeAsync(model.Id, User(userId), CancellationToken.None);

        // Assert
        outcome.Change.ShouldBe(ModelReactionChange.Applied);
    }

    [Fact(DisplayName = "When a moderator likes a private model, like is Applied.")]
    public async Task Like_PrivateModerator_ReturnsApplied()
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
            .ReturnsAsync(ModelReactionType.Like);
        _repository.Setup(r => r.TryAddAsync(model.Id, userId, ModelReactionType.Like, It.IsAny<CancellationToken>())).ReturnsAsync(true);
        _repository.Setup(r => r.GetCountsAsync(model.Id, It.IsAny<CancellationToken>())).ReturnsAsync((1, 0));

        // Act
        var outcome = await _service.LikeAsync(model.Id, User(userId), CancellationToken.None);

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
