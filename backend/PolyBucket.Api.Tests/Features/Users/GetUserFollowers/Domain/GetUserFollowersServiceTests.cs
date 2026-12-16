using Moq;
using PolyBucket.Api.Features.Users.Follow.Repository;
using PolyBucket.Api.Features.Users.GetUserFollowers.Domain;
using PolyBucket.Api.Features.Users.GetUserFollowers.Repository;
using PolyBucket.Database.Entities.Models;
using Shouldly;
using Xunit;

namespace PolyBucket.Api.Tests.Features.Users.GetUserFollowers.Domain;

public class GetUserFollowersServiceTests
{
    [Fact(DisplayName = "When the user is missing or deleted, get followers returns UserNotFound.")]
    public async Task GetFollowers_MissingUser_ReturnsUserNotFound()
    {
        // Arrange
        var repository = new Mock<IGetUserFollowersRepository>();
        repository
            .Setup(r => r.ResolveUserAsync(It.IsAny<GetUserFollowListQuery>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync((User?)null);
        var service = new GetUserFollowersService(repository.Object);

        // Act
        var (outcome, result) = await service.GetFollowersAsync(new GetUserFollowListQuery(), CancellationToken.None);

        // Assert
        outcome.ShouldBe(GetUserFollowListOutcome.UserNotFound);
        result.ShouldBeNull();
        repository.Verify(r => r.GetFollowersPageAsync(It.IsAny<Guid>(), It.IsAny<int>(), It.IsAny<int>(), It.IsAny<CancellationToken>()), Times.Never);
    }

    [Fact(DisplayName = "When a stranger requests a private profile, get followers returns ProfilePrivate.")]
    public async Task GetFollowers_PrivateStranger_ReturnsProfilePrivate()
    {
        // Arrange
        var user = Profile(isPublic: false);
        var repository = RepositoryResolving(user);
        var service = new GetUserFollowersService(repository.Object);

        // Act
        var (outcome, result) = await service.GetFollowersAsync(new GetUserFollowListQuery
        {
            RequestingUserId = Guid.NewGuid(),
            IsRequestingUserAdmin = false
        }, CancellationToken.None);

        // Assert
        outcome.ShouldBe(GetUserFollowListOutcome.ProfilePrivate);
        result.ShouldBeNull();
    }

    [Fact(DisplayName = "When the owner requests a private profile, get followers returns the page.")]
    public async Task GetFollowers_PrivateOwner_ReturnsSuccess()
    {
        // Arrange
        var user = Profile(isPublic: false);
        var repository = RepositoryResolving(user);
        var service = new GetUserFollowersService(repository.Object);

        // Act
        var (outcome, result) = await service.GetFollowersAsync(new GetUserFollowListQuery
        {
            RequestingUserId = user.Id,
            Page = 1,
            PageSize = 20
        }, CancellationToken.None);

        // Assert
        outcome.ShouldBe(GetUserFollowListOutcome.Success);
        result.ShouldNotBeNull();
        result!.TotalCount.ShouldBe(0);
    }

    [Fact(DisplayName = "When an admin requests a private profile, get followers returns the page.")]
    public async Task GetFollowers_PrivateAdmin_ReturnsSuccess()
    {
        // Arrange
        var user = Profile(isPublic: false);
        var row = new UserFollowListRow
        {
            Id = Guid.NewGuid(),
            Username = "fan",
            FollowedAt = new DateTime(2026, 1, 2, 0, 0, 0, DateTimeKind.Utc)
        };
        var repository = RepositoryResolving(user, [row], totalCount: 1);
        var service = new GetUserFollowersService(repository.Object);

        // Act
        var (outcome, result) = await service.GetFollowersAsync(new GetUserFollowListQuery
        {
            RequestingUserId = Guid.NewGuid(),
            IsRequestingUserAdmin = true,
            Page = 1,
            PageSize = 20
        }, CancellationToken.None);

        // Assert
        outcome.ShouldBe(GetUserFollowListOutcome.Success);
        result.ShouldNotBeNull();
        result!.TotalCount.ShouldBe(1);
        result.TotalPages.ShouldBe(1);
        result.Users.Single().Username.ShouldBe("fan");
    }

    [Fact(DisplayName = "When the page is past the last page, get followers returns an empty page and total 0.")]
    public async Task GetFollowers_EmptyPage_ReturnsSuccessWithTotalZero()
    {
        // Arrange
        var user = Profile(isPublic: true);
        var repository = RepositoryResolving(user, [], totalCount: 0);
        var service = new GetUserFollowersService(repository.Object);

        // Act
        var (outcome, result) = await service.GetFollowersAsync(new GetUserFollowListQuery
        {
            Page = 5,
            PageSize = 20
        }, CancellationToken.None);

        // Assert
        outcome.ShouldBe(GetUserFollowListOutcome.Success);
        result.ShouldNotBeNull();
        result!.Users.ShouldBeEmpty();
        result.TotalCount.ShouldBe(0);
        result.TotalPages.ShouldBe(0);
    }

    private static User Profile(bool isPublic) => new()
    {
        Id = Guid.NewGuid(),
        Email = "profile@test.com",
        Username = "profile",
        Salt = "salt",
        PasswordHash = "hash",
        IsProfilePublic = isPublic
    };

    private static Mock<IGetUserFollowersRepository> RepositoryResolving(
        User user,
        IReadOnlyList<UserFollowListRow>? rows = null,
        int totalCount = 0)
    {
        var repository = new Mock<IGetUserFollowersRepository>();
        repository
            .Setup(r => r.ResolveUserAsync(It.IsAny<GetUserFollowListQuery>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync(user);
        repository
            .Setup(r => r.GetFollowersPageAsync(user.Id, It.IsAny<int>(), It.IsAny<int>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync((rows ?? [], totalCount));
        return repository;
    }
}
