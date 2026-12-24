using System;
using System.Security.Claims;
using System.Text.Json;
using System.Threading;
using System.Threading.Tasks;
using Microsoft.AspNetCore.Http;
using Moq;
using PolyBucket.Database.Entities.Models;
using PolyBucket.Api.Features.Collections.Domain;
using PolyBucket.Api.Features.Collections.Domain.Enums;
using PolyBucket.Api.Features.ACL.Domain;
using PolyBucket.Api.Features.ACL.Services;
using PolyBucket.Api.Features.Collections.GetCollectionById.Domain;
using PolyBucket.Api.Features.Collections.GetCollectionById.Repository;
using PolyBucket.Api.Features.Models.GetModelThumbnail.Domain;
using PolyBucket.Database.Entities.Models.Enums;
using System.Linq;
using Shouldly;
using Xunit;

namespace PolyBucket.Api.Tests.Features.Collections.GetCollectionById;

public class GetCollectionByIdSanitizationTests
{
    private readonly Mock<ICollectionRepository> _repository = new();
    private readonly Mock<IHttpContextAccessor> _httpContextAccessor = new();
    private readonly Mock<IThumbnailUrlResolver> _thumbnails = new();
    private readonly Mock<IPermissionService> _permissions = new();
    private readonly GetCollectionByIdQueryHandler _handler;

    public GetCollectionByIdSanitizationTests()
    {
        _httpContextAccessor.Setup(x => x.HttpContext).Returns((HttpContext?)null);
        _permissions
            .Setup(p => p.HasPermissionAsync(It.IsAny<Guid>(), PermissionConstants.MODEL_VIEW_PRIVATE))
            .ReturnsAsync(false);
        _thumbnails
            .Setup(s => s.ResolveAsync(It.IsAny<Guid>(), It.IsAny<PrivacySettings>(), It.IsAny<string?>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync((Guid id, PrivacySettings _, string? url, CancellationToken _) =>
                string.IsNullOrWhiteSpace(url) ? url : $"/api/models/{id}/thumbnail/{url.Split('/')[^1]}");
        _handler = new GetCollectionByIdQueryHandler(
            _repository.Object,
            _httpContextAccessor.Object,
            _thumbnails.Object,
            _permissions.Object);
    }

    [Fact(DisplayName = "When getting a public collection, the handler returns a DTO without leaking owner credentials or password hashes.")]
    public async Task Handle_PublicCollection_DoesNotLeakSensitiveData()
    {
        // Arrange
        var collectionId = Guid.NewGuid();
        var ownerId = Guid.NewGuid();
        var collection = new Collection
        {
            Id = collectionId,
            Name = "Public Set",
            Visibility = CollectionVisibility.Public,
            OwnerId = ownerId,
            PasswordHash = "hashed-collection-password",
            Owner = new User
            {
                Id = ownerId,
                Username = "alice",
                Email = "alice@example.com",
                Salt = "super-secret-salt",
                PasswordHash = "super-secret-hash"
            }
        };

        _repository.Setup(r => r.GetCollectionByIdAsync(collectionId)).ReturnsAsync(collection);

        // Act
        var response = await _handler.Handle(new GetCollectionByIdQuery { Id = collectionId }, CancellationToken.None);

        // Assert
        response.Collection.ShouldNotBeNull();
        response.RequiresPassword.ShouldBeFalse();
        response.Collection!.IsPasswordProtected.ShouldBeTrue();
        response.Collection.Owner!.Username.ShouldBe("alice");

        var json = JsonSerializer.Serialize(response.Collection);
        json.ShouldNotContain("super-secret-hash");
        json.ShouldNotContain("super-secret-salt");
        json.ShouldNotContain("hashed-collection-password");
        json.ShouldNotContain("passwordHash", Case.Insensitive);
        json.ShouldNotContain("salt", Case.Insensitive);
        json.ShouldNotContain("alice@example.com");
    }

    [Fact(DisplayName = "When a collection model thumbnail is an object key, the handler returns the stable cover path.")]
    public async Task Handle_ModelThumbnailObjectKey_ReturnsStablePath()
    {
        // Arrange
        var collectionId = Guid.NewGuid();
        var modelId = Guid.NewGuid();
        var collection = new Collection
        {
            Id = collectionId,
            Name = "Public Set",
            Visibility = CollectionVisibility.Public,
            OwnerId = Guid.NewGuid(),
            CollectionModels =
            [
                new CollectionModel
                {
                    CollectionId = collectionId,
                    ModelId = modelId,
                    Model = new Model
                    {
                        Id = modelId,
                        Name = "linear trap",
                        Privacy = PrivacySettings.Public,
                        ThumbnailUrl = "models/example/preview.png"
                    }
                }
            ]
        };
        _repository.Setup(r => r.GetCollectionByIdAsync(collectionId)).ReturnsAsync(collection);

        // Act
        var response = await _handler.Handle(new GetCollectionByIdQuery { Id = collectionId }, CancellationToken.None);

        // Assert
        response.Collection.ShouldNotBeNull();
        response.Collection!.CollectionModels[0].Model!.ThumbnailUrl.ShouldBe($"/api/models/{modelId}/thumbnail/preview.png");
    }

    [Fact(DisplayName = "When the owner opens an unlisted collection, the handler returns the collection without a password challenge.")]
    public async Task Handle_OwnerOfUnlistedCollection_ReturnsCollection()
    {
        // Arrange
        var collectionId = Guid.NewGuid();
        var ownerId = Guid.NewGuid();
        SignIn(ownerId);
        var collection = new Collection
        {
            Id = collectionId,
            Name = "Owner Shelf",
            Visibility = CollectionVisibility.Unlisted,
            OwnerId = ownerId,
            PasswordHash = "hashed-collection-password"
        };
        _repository.Setup(r => r.GetCollectionByIdAsync(collectionId)).ReturnsAsync(collection);

        // Act
        var response = await _handler.Handle(new GetCollectionByIdQuery { Id = collectionId }, CancellationToken.None);

        // Assert
        response.RequiresPassword.ShouldBeFalse();
        response.Collection.ShouldNotBeNull();
        response.Collection!.Name.ShouldBe("Owner Shelf");
    }

    [Fact(DisplayName = "When a non-owner opens a password-protected unlisted collection, the handler requires a password and hides the models.")]
    public async Task Handle_PasswordProtectedUnlisted_RequiresPassword()
    {
        // Arrange
        var collectionId = Guid.NewGuid();
        var collection = new Collection
        {
            Id = collectionId,
            Name = "Locked Shelf",
            Visibility = CollectionVisibility.Unlisted,
            OwnerId = Guid.NewGuid(),
            PasswordHash = "hashed-collection-password"
        };
        _repository.Setup(r => r.GetCollectionByIdAsync(collectionId)).ReturnsAsync(collection);

        // Act
        var response = await _handler.Handle(new GetCollectionByIdQuery { Id = collectionId }, CancellationToken.None);

        // Assert
        response.RequiresPassword.ShouldBeTrue();
        response.Collection.ShouldBeNull();
    }

    [Fact(DisplayName = "When a non-owner opens an unlisted collection with no password, the handler returns the collection.")]
    public async Task Handle_OpenUnlisted_ReturnsCollection()
    {
        // Arrange
        var collectionId = Guid.NewGuid();
        var collection = new Collection
        {
            Id = collectionId,
            Name = "Open Shelf",
            Visibility = CollectionVisibility.Unlisted,
            OwnerId = Guid.NewGuid()
        };
        _repository.Setup(r => r.GetCollectionByIdAsync(collectionId)).ReturnsAsync(collection);

        // Act
        var response = await _handler.Handle(new GetCollectionByIdQuery { Id = collectionId }, CancellationToken.None);

        // Assert
        response.RequiresPassword.ShouldBeFalse();
        response.Collection.ShouldNotBeNull();
        response.Collection!.Name.ShouldBe("Open Shelf");
    }

    [Fact(DisplayName = "When a non-owner opens a private collection, the handler hides it.")]
    public async Task Handle_PrivateCollectionForOtherUser_ReturnsNotFound()
    {
        // Arrange
        var collectionId = Guid.NewGuid();
        SignIn(Guid.NewGuid());
        var collection = new Collection
        {
            Id = collectionId,
            Name = "Private Shelf",
            Visibility = CollectionVisibility.Private,
            OwnerId = Guid.NewGuid()
        };
        _repository.Setup(r => r.GetCollectionByIdAsync(collectionId)).ReturnsAsync(collection);

        // Act
        var response = await _handler.Handle(new GetCollectionByIdQuery { Id = collectionId }, CancellationToken.None);

        // Assert
        response.RequiresPassword.ShouldBeFalse();
        response.Collection.ShouldBeNull();
    }

    [Fact(DisplayName = "When a collection contains another user's private model, a stranger does not see it or its thumbnail.")]
    public async Task Handle_OtherUsersPrivateModel_OmittedForStranger()
    {
        // Arrange
        var collectionId = Guid.NewGuid();
        var ownerId = Guid.NewGuid();
        var privateModelId = Guid.NewGuid();
        var strangerId = Guid.NewGuid();
        SignIn(strangerId);
        var collection = new Collection
        {
            Id = collectionId,
            Name = "Public Set",
            Visibility = CollectionVisibility.Public,
            OwnerId = ownerId,
            CollectionModels =
            [
                new CollectionModel
                {
                    CollectionId = collectionId,
                    ModelId = privateModelId,
                    Model = new Model
                    {
                        Id = privateModelId,
                        Name = "secret-part",
                        AuthorId = Guid.NewGuid(),
                        Privacy = PrivacySettings.Private,
                        ThumbnailUrl = "models/secret/cover.png"
                    }
                }
            ]
        };
        _repository.Setup(r => r.GetCollectionByIdAsync(collectionId)).ReturnsAsync(collection);

        // Act
        var response = await _handler.Handle(new GetCollectionByIdQuery { Id = collectionId }, CancellationToken.None);

        // Assert
        response.Collection!.CollectionModels.ShouldBeEmpty();
        _thumbnails.Verify(
            s => s.ResolveAsync(privateModelId, PrivacySettings.Private, It.IsAny<string?>(), It.IsAny<CancellationToken>()),
            Times.Never);
    }

    [Fact(DisplayName = "When the viewer holds model.view.private, another user's private model remains visible.")]
    public async Task Handle_ModelViewPrivate_SeesPrivateModel()
    {
        // Arrange
        var collectionId = Guid.NewGuid();
        var viewerId = Guid.NewGuid();
        var privateModelId = Guid.NewGuid();
        SignIn(viewerId);
        _permissions
            .Setup(p => p.HasPermissionAsync(viewerId, PermissionConstants.MODEL_VIEW_PRIVATE))
            .ReturnsAsync(true);
        var collection = new Collection
        {
            Id = collectionId,
            Name = "Public Set",
            Visibility = CollectionVisibility.Public,
            OwnerId = Guid.NewGuid(),
            CollectionModels =
            [
                new CollectionModel
                {
                    CollectionId = collectionId,
                    ModelId = privateModelId,
                    Model = new Model
                    {
                        Id = privateModelId,
                        Name = "secret-part",
                        AuthorId = Guid.NewGuid(),
                        Privacy = PrivacySettings.Private
                    }
                }
            ]
        };
        _repository.Setup(r => r.GetCollectionByIdAsync(collectionId)).ReturnsAsync(collection);

        // Act
        var response = await _handler.Handle(new GetCollectionByIdQuery { Id = collectionId }, CancellationToken.None);

        // Assert
        response.Collection!.CollectionModels.Single().Model!.Name.ShouldBe("secret-part");
    }

    [Fact(DisplayName = "When a collection model is soft-deleted, it is omitted from the response.")]
    public async Task Handle_SoftDeletedModel_Omitted()
    {
        // Arrange
        var collectionId = Guid.NewGuid();
        var modelId = Guid.NewGuid();
        var collection = new Collection
        {
            Id = collectionId,
            Name = "Public Set",
            Visibility = CollectionVisibility.Public,
            OwnerId = Guid.NewGuid(),
            CollectionModels =
            [
                new CollectionModel
                {
                    CollectionId = collectionId,
                    ModelId = modelId,
                    Model = new Model
                    {
                        Id = modelId,
                        Name = "gone-part",
                        AuthorId = Guid.NewGuid(),
                        Privacy = PrivacySettings.Public,
                        DeletedAt = DateTime.UtcNow
                    }
                }
            ]
        };
        _repository.Setup(r => r.GetCollectionByIdAsync(collectionId)).ReturnsAsync(collection);

        // Act
        var response = await _handler.Handle(new GetCollectionByIdQuery { Id = collectionId }, CancellationToken.None);

        // Assert
        response.Collection!.CollectionModels.ShouldBeEmpty();
    }

    private void SignIn(Guid userId)
    {
        var context = new DefaultHttpContext();
        context.User = new ClaimsPrincipal(new ClaimsIdentity(
            [new Claim(ClaimTypes.NameIdentifier, userId.ToString())],
            "test"));
        _httpContextAccessor.Setup(x => x.HttpContext).Returns(context);
    }
}
