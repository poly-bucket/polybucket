using System;
using System.Collections.Generic;
using System.Linq;
using System.Security.Claims;
using System.Threading;
using System.Threading.Tasks;
using Microsoft.AspNetCore.Http;
using Microsoft.Extensions.Logging;
using Moq;
using PolyBucket.Api.Features.ACL.Domain;
using PolyBucket.Api.Features.ACL.Services;
using PolyBucket.Api.Features.Models.GetModelById.Domain;
using PolyBucket.Api.Features.Models.GetModelById.Repository;
using PolyBucket.Api.Features.Federation.Domain;
using PolyBucket.Api.Features.Models.GetModelThumbnail.Domain;
using PolyBucket.Api.Features.SystemSettings.Services;
using PolyBucket.Database.Entities.ACL;
using PolyBucket.Database.Entities.Models;
using PolyBucket.Database.Entities.Models.Enums;
using Shouldly;
using Xunit;

namespace PolyBucket.Api.Tests.Features.Models.GetModelById;

public class GetModelByIdQueryHandlerTests
{
    private readonly Mock<IGetModelByIdRepository> _repository = new();
    private readonly Mock<IPermissionService> _permissions = new();
    private readonly Mock<IHttpContextAccessor> _http = new();
    private readonly Mock<ISiteModelVersioningPolicy> _versioning = new();
    private readonly Mock<IFederatedProvenanceLookup> _provenance = new();
    private readonly GetModelByIdQueryHandler _handler;

    public GetModelByIdQueryHandlerTests()
    {
        _versioning.Setup(v => v.IsModelVersioningEnabledAsync(It.IsAny<CancellationToken>())).ReturnsAsync(true);
        _provenance
            .Setup(p => p.GetByInstanceIdsAsync(It.IsAny<IEnumerable<Guid>>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync(new Dictionary<Guid, FederatedProvenance>());
        var thumbnails = new Mock<IThumbnailUrlResolver>();
        thumbnails
            .Setup(t => t.ResolveAsync(It.IsAny<Guid>(), It.IsAny<PrivacySettings>(), It.IsAny<string?>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync((Guid _, PrivacySettings _, string? url, CancellationToken _) => url);
        _handler = new GetModelByIdQueryHandler(
            _repository.Object,
            new Mock<ILogger<GetModelByIdQueryHandler>>().Object,
            _permissions.Object,
            _http.Object,
            new Mock<IStorageService>().Object,
            _versioning.Object,
            thumbnails.Object,
            _provenance.Object);
    }

    [Fact(DisplayName = "When a federated model has a known peer, the handler adds provenance to the DTO.")]
    public async Task Handle_FederatedModel_AddsProvenance()
    {
        // Arrange
        var peerId = Guid.NewGuid();
        const string remoteModelId = "33333333-3333-3333-3333-333333333333";
        var model = ModelFor(PrivacySettings.Public, isPublic: true);
        model.IsFederated = true;
        model.RemoteInstanceId = peerId.ToString();
        model.RemoteModelId = remoteModelId;
        _provenance
            .Setup(p => p.GetByInstanceIdsAsync(
                It.Is<IEnumerable<Guid>>(ids => ids.Single() == peerId),
                It.IsAny<CancellationToken>()))
            .ReturnsAsync(new Dictionary<Guid, FederatedProvenance>
            {
                [peerId] = new FederatedProvenance(peerId, "Peer Gamma", "https://peer.gamma.example")
            });

        // Act
        var response = await _handler.Handle(new GetModelByIdQuery { Id = model.Id }, CancellationToken.None);

        // Assert
        response.Model.RemoteInstanceName.ShouldBe("Peer Gamma");
        response.Model.RemoteSourceUrl.ShouldBe($"https://peer.gamma.example/models/{remoteModelId}");
    }

    [Fact(DisplayName = "When the model id is unknown, the handler throws KeyNotFoundException.")]
    public async Task Handle_MissingModel_ThrowsKeyNotFound()
    {
        // Arrange
        var id = Guid.NewGuid();
        _repository.Setup(r => r.GetModelByIdAsync(id)).ReturnsAsync((Model?)null);

        // Act
        var error = await Should.ThrowAsync<KeyNotFoundException>(() =>
            _handler.Handle(new GetModelByIdQuery { Id = id }, CancellationToken.None));

        // Assert
        error.Message.ShouldContain(id.ToString());
    }

    [Fact(DisplayName = "When a public model is public, an anonymous caller receives it.")]
    public async Task Handle_PublicModel_AllowsAnonymous()
    {
        // Arrange
        var model = ModelFor(PrivacySettings.Public, isPublic: true);

        // Act
        var response = await _handler.Handle(new GetModelByIdQuery { Id = model.Id }, CancellationToken.None);

        // Assert
        response.Model.Id.ShouldBe(model.Id);
        response.Model.Name.ShouldBe("Visible");
    }

    [Fact(DisplayName = "When a public model is not marked public, an anonymous caller is denied.")]
    public async Task Handle_PublicFlagFalse_DeniesAnonymous()
    {
        // Arrange
        var model = ModelFor(PrivacySettings.Public, isPublic: false);

        // Act
        var error = await Should.ThrowAsync<UnauthorizedAccessException>(() =>
            _handler.Handle(new GetModelByIdQuery { Id = model.Id }, CancellationToken.None));

        // Assert
        error.Message.ShouldContain("permission");
    }

    [Fact(DisplayName = "When a private model is requested anonymously, the handler denies access.")]
    public async Task Handle_PrivateAnonymous_DeniesAccess()
    {
        // Arrange
        var model = ModelFor(PrivacySettings.Private, isPublic: false);

        // Act / Assert
        await Should.ThrowAsync<UnauthorizedAccessException>(() =>
            _handler.Handle(new GetModelByIdQuery { Id = model.Id }, CancellationToken.None));
    }

    [Fact(DisplayName = "When a stranger requests a private model, the handler denies access.")]
    public async Task Handle_PrivateStranger_DeniesAccess()
    {
        // Arrange
        var model = ModelFor(PrivacySettings.Private, isPublic: false);
        SignIn(Guid.NewGuid());
        GivenRole(isAdmin: false, roleName: "User");

        // Act / Assert
        await Should.ThrowAsync<UnauthorizedAccessException>(() =>
            _handler.Handle(new GetModelByIdQuery { Id = model.Id }, CancellationToken.None));
    }

    [Fact(DisplayName = "When the owner requests a private model, the handler returns it.")]
    public async Task Handle_PrivateOwner_ReturnsModel()
    {
        // Arrange
        var ownerId = Guid.NewGuid();
        var model = ModelFor(PrivacySettings.Private, isPublic: false, authorId: ownerId);
        SignIn(ownerId);

        // Act
        var response = await _handler.Handle(new GetModelByIdQuery { Id = model.Id }, CancellationToken.None);

        // Assert
        response.Model.AuthorId.ShouldBe(ownerId);
    }

    [Fact(DisplayName = "When an admin requests a private model, the handler returns it.")]
    public async Task Handle_PrivateAdmin_ReturnsModel()
    {
        // Arrange
        var model = ModelFor(PrivacySettings.Private, isPublic: false);
        SignIn(Guid.NewGuid());
        GivenRole(isAdmin: true, roleName: "Admin");

        // Act
        var response = await _handler.Handle(new GetModelByIdQuery { Id = model.Id }, CancellationToken.None);

        // Assert
        response.Model.Id.ShouldBe(model.Id);
    }

    [Fact(DisplayName = "When a moderator requests a private model, the handler returns it.")]
    public async Task Handle_PrivateModerator_ReturnsModel()
    {
        // Arrange
        var model = ModelFor(PrivacySettings.Private, isPublic: false);
        SignIn(Guid.NewGuid());
        GivenRole(isAdmin: false, roleName: "Moderator");

        // Act
        var response = await _handler.Handle(new GetModelByIdQuery { Id = model.Id }, CancellationToken.None);

        // Assert
        response.Model.Id.ShouldBe(model.Id);
    }

    [Fact(DisplayName = "When an unlisted model is requested anonymously, the handler denies access.")]
    public async Task Handle_UnlistedAnonymous_DeniesAccess()
    {
        // Arrange
        var model = ModelFor(PrivacySettings.Unlisted, isPublic: false);

        // Act / Assert
        await Should.ThrowAsync<UnauthorizedAccessException>(() =>
            _handler.Handle(new GetModelByIdQuery { Id = model.Id }, CancellationToken.None));
    }

    [Fact(DisplayName = "When a signed-in stranger requests an unlisted model, the handler returns it.")]
    public async Task Handle_UnlistedStranger_ReturnsModel()
    {
        // Arrange
        var model = ModelFor(PrivacySettings.Unlisted, isPublic: false);
        SignIn(Guid.NewGuid());
        GivenRole(isAdmin: false, roleName: "User");

        // Act
        var response = await _handler.Handle(new GetModelByIdQuery { Id = model.Id }, CancellationToken.None);

        // Assert
        response.Model.Id.ShouldBe(model.Id);
    }

    [Fact(DisplayName = "When versioning is disabled, a stranger receives an empty version list.")]
    public async Task Handle_VersioningDisabled_StrangerGetsNoVersions()
    {
        // Arrange
        var model = ModelFor(PrivacySettings.Public, isPublic: true);
        model.Versions = [new ModelVersion { Id = Guid.NewGuid(), Name = "v9", VersionNumber = 2 }];
        SignIn(Guid.NewGuid());
        _versioning.Setup(v => v.IsModelVersioningEnabledAsync(It.IsAny<CancellationToken>())).ReturnsAsync(false);
        _versioning
            .Setup(v => v.CanViewVersionHistoryWhenDisabledAsync(It.IsAny<ClaimsPrincipal>(), model.AuthorId, It.IsAny<CancellationToken>()))
            .ReturnsAsync(false);

        // Act
        var response = await _handler.Handle(new GetModelByIdQuery { Id = model.Id }, CancellationToken.None);

        // Assert
        response.Model.Versions.ShouldBeEmpty();
    }

    [Fact(DisplayName = "When versioning is disabled, the owner still receives stored versions.")]
    public async Task Handle_VersioningDisabled_OwnerKeepsVersions()
    {
        // Arrange
        var ownerId = Guid.NewGuid();
        var model = ModelFor(PrivacySettings.Public, isPublic: true, authorId: ownerId);
        model.Versions = [new ModelVersion { Id = Guid.NewGuid(), Name = "v9", VersionNumber = 2 }];
        SignIn(ownerId);
        _versioning.Setup(v => v.IsModelVersioningEnabledAsync(It.IsAny<CancellationToken>())).ReturnsAsync(false);
        _versioning
            .Setup(v => v.CanViewVersionHistoryWhenDisabledAsync(It.IsAny<ClaimsPrincipal>(), ownerId, It.IsAny<CancellationToken>()))
            .ReturnsAsync(true);

        // Act
        var response = await _handler.Handle(new GetModelByIdQuery { Id = model.Id }, CancellationToken.None);

        // Assert
        response.Model.Versions.Count.ShouldBe(1);
        response.Model.Versions[0].Name.ShouldBe("v9");
    }

    [Fact(DisplayName = "When the caller has liked the model, the handler sets the like flag.")]
    public async Task Handle_CallerLike_SetsLikeFlag()
    {
        // Arrange
        var userId = Guid.NewGuid();
        var model = ModelFor(PrivacySettings.Public, isPublic: true);
        model.LikeCollection =
        [
            new Like { Id = Guid.NewGuid(), UserId = userId, ModelId = model.Id, Type = ModelReactionType.Like }
        ];
        SignIn(userId);

        // Act
        var response = await _handler.Handle(new GetModelByIdQuery { Id = model.Id }, CancellationToken.None);

        // Assert
        response.Model.IsLikedByCurrentUser.ShouldBeTrue();
        response.Model.IsDislikedByCurrentUser.ShouldBeFalse();
    }

    [Fact(DisplayName = "When the caller has disliked the model, the handler sets the dislike flag.")]
    public async Task Handle_CallerDislike_SetsDislikeFlag()
    {
        // Arrange
        var userId = Guid.NewGuid();
        var model = ModelFor(PrivacySettings.Public, isPublic: true);
        model.LikeCollection =
        [
            new Like { Id = Guid.NewGuid(), UserId = userId, ModelId = model.Id, Type = ModelReactionType.Dislike }
        ];
        SignIn(userId);

        // Act
        var response = await _handler.Handle(new GetModelByIdQuery { Id = model.Id }, CancellationToken.None);

        // Assert
        response.Model.IsLikedByCurrentUser.ShouldBeFalse();
        response.Model.IsDislikedByCurrentUser.ShouldBeTrue();
    }

    private Model ModelFor(PrivacySettings privacy, bool isPublic, Guid? authorId = null)
    {
        var model = new Model
        {
            Id = Guid.NewGuid(),
            Name = "Visible",
            AuthorId = authorId ?? Guid.NewGuid(),
            Privacy = privacy,
            IsPublic = isPublic
        };
        _repository.Setup(r => r.GetModelByIdAsync(model.Id)).ReturnsAsync(model);
        return model;
    }

    private void SignIn(Guid userId)
    {
        var principal = new ClaimsPrincipal(new ClaimsIdentity(
            [new Claim(ClaimTypes.NameIdentifier, userId.ToString())],
            "test"));
        _http.Setup(h => h.HttpContext).Returns(new DefaultHttpContext { User = principal });
        _permissions.Setup(p => p.IsAdminAsync(userId)).ReturnsAsync(false);
        _permissions.Setup(p => p.GetUserRoleAsync(userId)).ReturnsAsync((Role?)null);
    }

    private void GivenRole(bool isAdmin, string roleName)
    {
        _permissions.Setup(p => p.IsAdminAsync(It.IsAny<Guid>())).ReturnsAsync(isAdmin);
        _permissions.Setup(p => p.GetUserRoleAsync(It.IsAny<Guid>())).ReturnsAsync(new Role { Name = roleName });
        var canViewPrivate = isAdmin || roleName.Equals("Moderator", StringComparison.OrdinalIgnoreCase);
        _permissions
            .Setup(p => p.HasPermissionAsync(It.IsAny<Guid>(), PermissionConstants.MODEL_VIEW_PRIVATE))
            .ReturnsAsync(canViewPrivate);
    }
}
