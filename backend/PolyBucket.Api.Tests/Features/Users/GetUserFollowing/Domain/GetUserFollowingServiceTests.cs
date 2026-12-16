using Moq;
using PolyBucket.Api.Features.Users.Follow.Repository;
using PolyBucket.Api.Features.Users.GetUserFollowing.Domain;
using PolyBucket.Api.Features.Users.GetUserFollowing.Repository;
using PolyBucket.Database.Entities.Models;
using Shouldly;
using Xunit;

namespace PolyBucket.Api.Tests.Features.Users.GetUserFollowing.Domain;

public class GetUserFollowingServiceTests
{
    [Fact(DisplayName = "When the user is missing or deleted, get following returns UserNotFound.")]
    public async Task GetFollowing_MissingUser_ReturnsUserNotFound()
    {
        // Arrange
        var repository = new Mock<IGetUserFollowingRepository>();
        repository
            .Setup(r => r.ResolveUserAsync(It.IsAny<GetUserFollowingQuery>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync((User?)null);
        var service = new GetUserFollowingService(repository.Object);

        // Act
        var (outcome, result) = await service.GetFollowingAsync(new GetUserFollowingQuery(), CancellationToken.None);

        // Assert
        outcome.ShouldBe(GetUserFollowingOutcome.UserNotFound);
        result.ShouldBeNull();
        repository.Verify(r => r.GetFollowingPageAsync(It.IsAny<Guid>(), It.IsAny<int>(), It.IsAny<int>(), It.IsAny<CancellationToken>()), Times.Never);
    }

    [Fact(DisplayName = "When a stranger requests a private profile, get following returns ProfilePrivate.")]
    public async Task GetFollowing_PrivateStranger_ReturnsProfilePrivate()
    {
        // Arrange
        var user = Profile(isPublic: false);
        var repository = RepositoryResolving(user);
        var service = new GetUserFollowingService(repository.Object);

        // Act
        var (outcome, result) = await service.GetFollowingAsync(new GetUserFollowingQuery
        {
            RequestingUserId = Guid.NewGuid(),
            IsRequestingUserAdmin = false
        }, CancellationToken.None);

        // Assert
        outcome.ShouldBe(GetUserFollowingOutcome.ProfilePrivate);
        result.ShouldBeNull();
    }

    [Fact(DisplayName = "When the owner requests a private profile, get following returns the page.")]
    public async Task GetFollowing_PrivateOwner_ReturnsSuccess()
    {
        // Arrange
        var user = Profile(isPublic: false);
        var repository = RepositoryResolving(user);
        var service = new GetUserFollowingService(repository.Object);

        // Act
        var (outcome, result) = await service.GetFollowingAsync(new GetUserFollowingQuery
        {
            RequestingUserId = user.Id,
            Page = 1,
            PageSize = 20
        }, CancellationToken.None);

        // Assert
        outcome.ShouldBe(GetUserFollowingOutcome.Success);
        result.ShouldNotBeNull();
        result!.TotalCount.ShouldBe(0);
    }

    [Fact(DisplayName = "When an admin requests a private profile, get following returns the page.")]
    public async Task GetFollowing_PrivateAdmin_ReturnsSuccess()
    {
        // Arrange
        var user = Profile(isPublic: false);
        var row = new UserFollowListRow
        {
            Id = Guid.NewGuid(),
            Username = "maker",
            FollowedAt = new DateTime(2026, 1, 2, 0, 0, 0, DateTimeKind.Utc)
        };
        var repository = RepositoryResolving(user, [row], totalCount: 1);
        var service = new GetUserFollowingService(repository.Object);

        // Act
        var (outcome, result) = await service.GetFollowingAsync(new GetUserFollowingQuery
        {
            RequestingUserId = Guid.NewGuid(),
            IsRequestingUserAdmin = true,
            Page = 1,
            PageSize = 20
        }, CancellationToken.None);

        // Assert
        outcome.ShouldBe(GetUserFollowingOutcome.Success);
        result.ShouldNotBeNull();
        result!.TotalCount.ShouldBe(1);
        result.TotalPages.ShouldBe(1);
        result.Users.Single().Username.ShouldBe("maker");
    }

    [Fact(DisplayName = "When the page is past the last page, get following returns an empty page and total 0.")]
    public async Task GetFollowing_EmptyPage_ReturnsSuccessWithTotalZero()
    {
        // Arrange
        var user = Profile(isPublic: true);
        var repository = RepositoryResolving(user, [], totalCount: 0);
        var service = new GetUserFollowingService(repository.Object);

        // Act
        var (outcome, result) = await service.GetFollowingAsync(new GetUserFollowingQuery
        {
            Page = 5,
            PageSize = 20
        }, CancellationToken.None);

        // Assert
        outcome.ShouldBe(GetUserFollowingOutcome.Success);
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

    private static Mock<IGetUserFollowingRepository> RepositoryResolving(
        User user,
        IReadOnlyList<UserFollowListRow>? rows = null,
        int totalCount = 0)
    {
        var repository = new Mock<IGetUserFollowingRepository>();
        repository
            .Setup(r => r.ResolveUserAsync(It.IsAny<GetUserFollowingQuery>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync(user);
        repository
            .Setup(r => r.GetFollowingPageAsync(user.Id, It.IsAny<int>(), It.IsAny<int>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync((rows ?? [], totalCount));
        return repository;
    }
}
