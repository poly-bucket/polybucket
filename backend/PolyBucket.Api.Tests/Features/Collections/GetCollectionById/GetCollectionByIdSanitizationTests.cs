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
using PolyBucket.Api.Features.Collections.GetCollectionById.Domain;
using PolyBucket.Api.Features.Collections.GetCollectionById.Repository;
using Shouldly;
using Xunit;

namespace PolyBucket.Api.Tests.Features.Collections.GetCollectionById;

public class GetCollectionByIdSanitizationTests
{
    private readonly Mock<ICollectionRepository> _repository = new();
    private readonly Mock<IHttpContextAccessor> _httpContextAccessor = new();
    private readonly Mock<IStorageService> _storage = new();
    private readonly GetCollectionByIdQueryHandler _handler;

    public GetCollectionByIdSanitizationTests()
    {
        _httpContextAccessor.Setup(x => x.HttpContext).Returns((HttpContext?)null);
        _storage
            .Setup(s => s.GetPresignedUrlAsync(It.IsAny<string>(), It.IsAny<TimeSpan>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync((string key, TimeSpan _, CancellationToken _) => $"https://storage.example/{key}");
        _handler = new GetCollectionByIdQueryHandler(_repository.Object, _httpContextAccessor.Object, _storage.Object);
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

    [Fact(DisplayName = "When a collection model thumbnail is an object key, the handler returns a presigned image URL.")]
    public async Task Handle_ModelThumbnailObjectKey_ReturnsPresignedUrl()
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
        response.Collection!.CollectionModels[0].Model!.ThumbnailUrl.ShouldBe("https://storage.example/models/example/preview.png");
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

    private void SignIn(Guid userId)
    {
        var context = new DefaultHttpContext();
        context.User = new ClaimsPrincipal(new ClaimsIdentity(
            [new Claim(ClaimTypes.NameIdentifier, userId.ToString())],
            "test"));
        _httpContextAccessor.Setup(x => x.HttpContext).Returns(context);
    }
}
