using System;
using PolyBucket.Database.Entities.Comments;
using Shouldly;
using Xunit;

namespace PolyBucket.Api.Tests.Features.Comments.Domain;

public class EnhancedCommentEditPolicyTests
{
    [Fact(DisplayName = "When the user is the author and the comment is not moderated, CanBeEditedBy returns true.")]
    public void CanBeEditedBy_Author_ReturnsTrue()
    {
        // Arrange
        var authorId = Guid.NewGuid();
        var comment = new EnhancedComment { AuthorId = authorId };

        // Act
        var allowed = comment.CanBeEditedBy(authorId);

        // Assert
        allowed.ShouldBeTrue();
    }

    [Fact(DisplayName = "When another user lacks edit-any, CanBeEditedBy returns false.")]
    public void CanBeEditedBy_OtherUser_ReturnsFalse()
    {
        // Arrange
        var comment = new EnhancedComment { AuthorId = Guid.NewGuid() };

        // Act
        var allowed = comment.CanBeEditedBy(Guid.NewGuid());

        // Assert
        allowed.ShouldBeFalse();
    }

    [Fact(DisplayName = "When the user has edit-any, CanBeEditedBy returns true for a non-author.")]
    public void CanBeEditedBy_EditAny_ReturnsTrue()
    {
        // Arrange
        var comment = new EnhancedComment { AuthorId = Guid.NewGuid() };

        // Act
        var allowed = comment.CanBeEditedBy(Guid.NewGuid(), canEditAny: true);

        // Assert
        allowed.ShouldBeTrue();
    }

    [Fact(DisplayName = "When the comment is moderated, CanBeEditedBy returns false even with edit-any.")]
    public void CanBeEditedBy_Moderated_ReturnsFalse()
    {
        // Arrange
        var authorId = Guid.NewGuid();
        var comment = new EnhancedComment { AuthorId = authorId, IsModerated = true };

        // Act
        var authorAllowed = comment.CanBeEditedBy(authorId);
        var editAnyAllowed = comment.CanBeEditedBy(Guid.NewGuid(), canEditAny: true);

        // Assert
        authorAllowed.ShouldBeFalse();
        editAnyAllowed.ShouldBeFalse();
    }
}