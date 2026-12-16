using PolyBucket.Api.Features.Users.Follow.Domain;
using PolyBucket.Database.Entities.Models;
using Shouldly;
using Xunit;

namespace PolyBucket.Api.Tests.Features.Users.Follow.Domain;

public class UserFollowAccessTests
{
    [Fact(DisplayName = "When the profile is public, a caller with no id can view follow lists.")]
    public void CanViewFollowLists_PublicProfile_NoCaller_Allows()
    {
        // Arrange
        var target = User(isPublic: true);

        // Act
        var allowed = UserFollowAccess.CanViewFollowLists(target, null, false);

        // Assert
        allowed.ShouldBeTrue();
    }

    [Fact(DisplayName = "When the profile is private, a caller with no id cannot view follow lists.")]
    public void CanViewFollowLists_PrivateProfile_NoCaller_Denies()
    {
        // Arrange
        var target = User(isPublic: false);

        // Act
        var allowed = UserFollowAccess.CanViewFollowLists(target, null, false);

        // Assert
        allowed.ShouldBeFalse();
    }

    [Fact(DisplayName = "When the profile is private, the owner can view follow lists.")]
    public void CanViewFollowLists_PrivateProfile_Owner_Allows()
    {
        // Arrange
        var target = User(isPublic: false);

        // Act
        var allowed = UserFollowAccess.CanViewFollowLists(target, target.Id, false);

        // Assert
        allowed.ShouldBeTrue();
    }

    [Fact(DisplayName = "When the profile is private, an admin can view follow lists.")]
    public void CanViewFollowLists_PrivateProfile_Admin_Allows()
    {
        // Arrange
        var target = User(isPublic: false);

        // Act
        var allowed = UserFollowAccess.CanViewFollowLists(target, Guid.NewGuid(), true);

        // Assert
        allowed.ShouldBeTrue();
    }

    [Fact(DisplayName = "When the profile is private, another user cannot view follow lists.")]
    public void CanViewFollowLists_PrivateProfile_OtherUser_Denies()
    {
        // Arrange
        var target = User(isPublic: false);

        // Act
        var allowed = UserFollowAccess.CanViewFollowLists(target, Guid.NewGuid(), false);

        // Assert
        allowed.ShouldBeFalse();
    }

    private static User User(bool isPublic) => new()
    {
        Id = Guid.NewGuid(),
        Email = "target@test.com",
        Username = "target",
        Salt = "salt",
        PasswordHash = "hash",
        IsProfilePublic = isPublic
    };
}
