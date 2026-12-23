using Moq;
using PolyBucket.Api.Features.ACL.Services;
using PolyBucket.Api.Features.Comments.Domain;
using PolyBucket.Database.Entities.Collections.Enums;
using PolyBucket.Database.Entities.Comments;
using PolyBucket.Database.Entities.Models.Enums;
using Shouldly;
using Xunit;

namespace PolyBucket.Api.Tests.Features.Comments.Domain;

public class CommentTargetAccessEvaluatorTests
{
    private readonly Mock<ICommentTargetAccessRepository> _repository = new();
    private readonly Mock<IPermissionService> _permissionService = new();
    private readonly CommentTargetAccessEvaluator _evaluator;

    public CommentTargetAccessEvaluatorTests()
    {
        _evaluator = new CommentTargetAccessEvaluator(_repository.Object, _permissionService.Object);
    }

    [Fact(DisplayName = "When the caller is not signed in, target access is denied.")]
    public async Task CanAccessTarget_NoCaller_ReturnsFalse()
    {
        // Arrange
        var target = CommentTarget.ForModel(Guid.NewGuid());

        // Act
        var allowed = await _evaluator.CanAccessTargetAsync(target, null, CancellationToken.None);

        // Assert
        allowed.ShouldBeFalse();
    }

    [Fact(DisplayName = "When a model is public and published, any signed-in user can access comments.")]
    public async Task CanAccessTarget_PublicModel_ReturnsTrue()
    {
        // Arrange
        var modelId = Guid.NewGuid();
        var callerId = Guid.NewGuid();
        _repository.Setup(r => r.GetModelAsync(modelId, It.IsAny<CancellationToken>()))
            .ReturnsAsync(new CommentTargetModelSnapshot(Guid.NewGuid(), PrivacySettings.Public, IsPublic: true));

        // Act
        var allowed = await _evaluator.CanAccessTargetAsync(CommentTarget.ForModel(modelId), callerId, CancellationToken.None);

        // Assert
        allowed.ShouldBeTrue();
    }

    [Fact(DisplayName = "When a model is private, a stranger cannot access comments.")]
    public async Task CanAccessTarget_PrivateModel_Stranger_ReturnsFalse()
    {
        // Arrange
        var modelId = Guid.NewGuid();
        var authorId = Guid.NewGuid();
        var strangerId = Guid.NewGuid();
        _repository.Setup(r => r.GetModelAsync(modelId, It.IsAny<CancellationToken>()))
            .ReturnsAsync(new CommentTargetModelSnapshot(authorId, PrivacySettings.Private, IsPublic: false));
        _permissionService.Setup(p => p.IsAdminAsync(strangerId)).ReturnsAsync(false);
        _permissionService.Setup(p => p.GetUserRoleAsync(strangerId)).ReturnsAsync((Database.Entities.ACL.Role?)null);

        // Act
        var allowed = await _evaluator.CanAccessTargetAsync(CommentTarget.ForModel(modelId), strangerId, CancellationToken.None);

        // Assert
        allowed.ShouldBeFalse();
    }

    [Fact(DisplayName = "When a model is private, the author can access comments.")]
    public async Task CanAccessTarget_PrivateModel_Owner_ReturnsTrue()
    {
        // Arrange
        var modelId = Guid.NewGuid();
        var authorId = Guid.NewGuid();
        _repository.Setup(r => r.GetModelAsync(modelId, It.IsAny<CancellationToken>()))
            .ReturnsAsync(new CommentTargetModelSnapshot(authorId, PrivacySettings.Private, IsPublic: false));

        // Act
        var allowed = await _evaluator.CanAccessTargetAsync(CommentTarget.ForModel(modelId), authorId, CancellationToken.None);

        // Assert
        allowed.ShouldBeTrue();
    }

    [Fact(DisplayName = "When a model is unlisted, a signed-in stranger can access comments.")]
    public async Task CanAccessTarget_UnlistedModel_Stranger_ReturnsTrue()
    {
        // Arrange
        var modelId = Guid.NewGuid();
        _repository.Setup(r => r.GetModelAsync(modelId, It.IsAny<CancellationToken>()))
            .ReturnsAsync(new CommentTargetModelSnapshot(Guid.NewGuid(), PrivacySettings.Unlisted, IsPublic: false));
        _permissionService.Setup(p => p.IsAdminAsync(It.IsAny<Guid>())).ReturnsAsync(false);
        _permissionService.Setup(p => p.GetUserRoleAsync(It.IsAny<Guid>())).ReturnsAsync((Database.Entities.ACL.Role?)null);

        // Act
        var allowed = await _evaluator.CanAccessTargetAsync(CommentTarget.ForModel(modelId), Guid.NewGuid(), CancellationToken.None);

        // Assert
        allowed.ShouldBeTrue();
    }

    [Fact(DisplayName = "When a collection is private, only the owner can access comments.")]
    public async Task CanAccessTarget_PrivateCollection_NonOwner_ReturnsFalse()
    {
        // Arrange
        var collectionId = Guid.NewGuid();
        var ownerId = Guid.NewGuid();
        _repository.Setup(r => r.GetCollectionAsync(collectionId, It.IsAny<CancellationToken>()))
            .ReturnsAsync(new CommentTargetCollectionSnapshot(ownerId, CollectionVisibility.Private, HasPassword: false));

        // Act
        var allowed = await _evaluator.CanAccessTargetAsync(CommentTarget.ForCollection(collectionId), Guid.NewGuid(), CancellationToken.None);

        // Assert
        allowed.ShouldBeFalse();
    }

    [Fact(DisplayName = "When an unlisted collection requires a password, only the owner can access comments.")]
    public async Task CanAccessTarget_PasswordUnlistedCollection_Stranger_ReturnsFalse()
    {
        // Arrange
        var collectionId = Guid.NewGuid();
        var ownerId = Guid.NewGuid();
        _repository.Setup(r => r.GetCollectionAsync(collectionId, It.IsAny<CancellationToken>()))
            .ReturnsAsync(new CommentTargetCollectionSnapshot(ownerId, CollectionVisibility.Unlisted, HasPassword: true));

        // Act
        var allowed = await _evaluator.CanAccessTargetAsync(CommentTarget.ForCollection(collectionId), Guid.NewGuid(), CancellationToken.None);

        // Assert
        allowed.ShouldBeFalse();
    }

    [Fact(DisplayName = "When a profile is private, a stranger cannot access comments.")]
    public async Task CanAccessTarget_PrivateProfile_Stranger_ReturnsFalse()
    {
        // Arrange
        var profileId = Guid.NewGuid();
        _repository.Setup(r => r.GetUserAsync(profileId, It.IsAny<CancellationToken>()))
            .ReturnsAsync(new CommentTargetUserSnapshot(IsProfilePublic: false));
        _permissionService.Setup(p => p.IsAdminAsync(It.IsAny<Guid>())).ReturnsAsync(false);

        // Act
        var allowed = await _evaluator.CanAccessTargetAsync(CommentTarget.ForUserProfile(profileId), Guid.NewGuid(), CancellationToken.None);

        // Assert
        allowed.ShouldBeFalse();
    }

    [Fact(DisplayName = "When a profile is private, the owner can access comments.")]
    public async Task CanAccessTarget_PrivateProfile_Owner_ReturnsTrue()
    {
        // Arrange
        var profileId = Guid.NewGuid();
        _repository.Setup(r => r.GetUserAsync(profileId, It.IsAny<CancellationToken>()))
            .ReturnsAsync(new CommentTargetUserSnapshot(IsProfilePublic: false));

        // Act
        var allowed = await _evaluator.CanAccessTargetAsync(CommentTarget.ForUserProfile(profileId), profileId, CancellationToken.None);

        // Assert
        allowed.ShouldBeTrue();
    }

    [Fact(DisplayName = "When a comment target cannot be loaded, comment access is denied.")]
    public async Task CanAccessComment_MissingComment_ReturnsFalse()
    {
        // Arrange
        var commentId = Guid.NewGuid();
        _repository.Setup(r => r.GetCommentTargetAsync(commentId, It.IsAny<CancellationToken>()))
            .ReturnsAsync((CommentTargetCommentSnapshot?)null);

        // Act
        var allowed = await _evaluator.CanAccessCommentAsync(commentId, Guid.NewGuid(), CancellationToken.None);

        // Assert
        allowed.ShouldBeFalse();
    }
}