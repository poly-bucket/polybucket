using Moq;
using PolyBucket.Api.Common.Services;
using PolyBucket.Api.Features.Authentication.Services;
using PolyBucket.Api.Features.Collections.CreateCollection.Domain;
using PolyBucket.Api.Features.Collections.CreateCollection.Repository;
using Shouldly;
using Xunit;

namespace PolyBucket.Api.Tests.Features.Collections.CreateCollection.Domain;

public class CreateCollectionCommandHandlerTests
{
    private readonly Mock<ICollectionRepository> _repository = new();
    private readonly Mock<IPasswordHasher> _hasher = new();
    private readonly Mock<IAvatarSvgValidator> _avatars = new();

    public CreateCollectionCommandHandlerTests()
    {
        _repository
            .Setup(r => r.CreateCollectionAsync(It.IsAny<Collection>()))
            .ReturnsAsync((Collection collection) => collection);
        _hasher.Setup(h => h.GenerateSalt()).Returns("salt");
        _hasher.Setup(h => h.HashPassword("secret-pass", "salt")).Returns("hashed-value");
    }

    [Fact(DisplayName = "When the caller has no user id, create throws UnauthorizedAccessException.")]
    public async Task Handle_MissingUser_Throws()
    {
        // Arrange
        var handler = Handler(null);

        // Act
        var act = () => handler.Handle(Command("Prints"), CancellationToken.None);

        // Assert
        await Should.ThrowAsync<UnauthorizedAccessException>(act);
        _repository.Verify(r => r.CreateCollectionAsync(It.IsAny<Collection>()), Times.Never);
    }

    [Fact(DisplayName = "When an unlisted collection has a password, the stored value is the hash.")]
    public async Task Handle_UnlistedPassword_StoresHash()
    {
        // Arrange
        Collection? saved = null;
        _repository
            .Setup(r => r.CreateCollectionAsync(It.IsAny<Collection>()))
            .Callback<Collection>(collection => saved = collection)
            .ReturnsAsync((Collection collection) => collection);

        // Act
        var result = await Handler(Guid.NewGuid()).Handle(
            Command("Prints", CollectionVisibility.Unlisted, "secret-pass"),
            CancellationToken.None);

        // Assert
        saved.ShouldNotBeNull();
        saved.PasswordHash.ShouldBe("hashed-value");
        result.IsPasswordProtected.ShouldBeTrue();
    }

    [Fact(DisplayName = "When a public or private collection includes a password, the password is ignored.")]
    public async Task Handle_PublicAndPrivate_IgnorePassword()
    {
        // Arrange
        var saved = new List<Collection>();
        _repository
            .Setup(r => r.CreateCollectionAsync(It.IsAny<Collection>()))
            .Callback<Collection>(collection => saved.Add(collection))
            .ReturnsAsync((Collection collection) => collection);
        var handler = Handler(Guid.NewGuid());

        // Act
        await handler.Handle(Command("Public", CollectionVisibility.Public, "secret-pass"), CancellationToken.None);
        await handler.Handle(Command("Private", CollectionVisibility.Private, "secret-pass"), CancellationToken.None);

        // Assert
        saved.Count.ShouldBe(2);
        saved.ShouldAllBe(collection => collection.PasswordHash == null);
        _hasher.Verify(h => h.HashPassword(It.IsAny<string>(), It.IsAny<string>()), Times.Never);
    }

    [Fact(DisplayName = "When the avatar is null, the stored avatar is null.")]
    public async Task Handle_NullAvatar_StoresNull()
    {
        // Arrange
        Collection? saved = null;
        _repository
            .Setup(r => r.CreateCollectionAsync(It.IsAny<Collection>()))
            .Callback<Collection>(collection => saved = collection)
            .ReturnsAsync((Collection collection) => collection);

        // Act
        await Handler(Guid.NewGuid()).Handle(Command("Prints", avatar: null), CancellationToken.None);

        // Assert
        saved.ShouldNotBeNull();
        saved.Avatar.ShouldBeNull();
        _avatars.Verify(
            v => v.TryValidate(It.IsAny<string?>(), out It.Ref<string?>.IsAny, out It.Ref<string?>.IsAny),
            Times.Never);
    }

    [Fact(DisplayName = "When the avatar is a URL, create throws ArgumentException.")]
    public async Task Handle_UrlAvatar_Throws()
    {
        // Arrange
        _avatars
            .Setup(v => v.TryValidate(It.IsAny<string?>(), out It.Ref<string?>.IsAny, out It.Ref<string?>.IsAny))
            .Returns(false);
        var handler = Handler(Guid.NewGuid());

        // Act
        var act = () => handler.Handle(Command("Prints", avatar: "https://example.com/a.svg"), CancellationToken.None);

        // Assert
        await Should.ThrowAsync<ArgumentException>(act);
    }

    private CreateCollectionCommandHandler Handler(Guid? userId) =>
        new(_repository.Object, CollectionTestUsers.Accessor(userId), _hasher.Object, _avatars.Object);

    private static CreateCollectionCommand Command(
        string name,
        CollectionVisibility visibility = CollectionVisibility.Private,
        string? password = null,
        string? avatar = null) =>
        new()
        {
            Name = name,
            Visibility = visibility,
            Password = password,
            Avatar = avatar
        };
}
