using System;
using PolyBucket.Api.Features.Comments.Domain;
using Shouldly;
using Xunit;

namespace PolyBucket.Api.Tests.Features.Comments.Domain;

public class CommentMentionRecipientResolverTests
{
    private static readonly Guid AuthorId = Guid.NewGuid();
    private static readonly Guid ModelAuthorId = Guid.NewGuid();
    private static readonly Guid RepliedToId = Guid.NewGuid();

    [Fact(DisplayName = "When one candidate matches a mention case-insensitively, that user is the recipient.")]
    public void Resolve_SingleCandidateCaseInsensitive_ReturnsRecipient()
    {
        // Arrange
        var codyId = Guid.NewGuid();
        var candidates = new[] { new MentionUserCandidate(codyId, "Cody") };

        // Act
        var result = CommentMentionRecipientResolver.Resolve(
            ["cody"],
            candidates,
            AuthorId,
            modelAuthorId: null,
            repliedToAuthorId: null);

        // Assert
        result.Count.ShouldBe(1);
        result[0].RecipientId.ShouldBe(codyId);
    }

    [Fact(DisplayName = "When two candidates differ only by case, no recipient is returned.")]
    public void Resolve_CaseCollidingCandidates_ReturnsEmpty()
    {
        // Arrange
        var candidates = new[]
        {
            new MentionUserCandidate(Guid.NewGuid(), "Cody"),
            new MentionUserCandidate(Guid.NewGuid(), "cody")
        };

        // Act
        var result = CommentMentionRecipientResolver.Resolve(
            ["cody"],
            candidates,
            AuthorId,
            modelAuthorId: null,
            repliedToAuthorId: null);

        // Assert
        result.ShouldBeEmpty();
    }

    [Fact(DisplayName = "When no candidate matches the mention, no recipient is returned.")]
    public void Resolve_UnknownMention_ReturnsEmpty()
    {
        // Arrange
        var candidates = new[] { new MentionUserCandidate(Guid.NewGuid(), "alice") };

        // Act
        var result = CommentMentionRecipientResolver.Resolve(
            ["nobody"],
            candidates,
            AuthorId,
            modelAuthorId: null,
            repliedToAuthorId: null);

        // Assert
        result.ShouldBeEmpty();
    }

    [Fact(DisplayName = "When the recipient is the comment author, model author, or replied-to author, they are excluded.")]
    public void Resolve_ExcludedRecipients_SkipsThem()
    {
        // Arrange
        var aliceId = Guid.NewGuid();
        var bobId = Guid.NewGuid();
        var candidates = new[]
        {
            new MentionUserCandidate(AuthorId, "author"),
            new MentionUserCandidate(ModelAuthorId, "modeler"),
            new MentionUserCandidate(RepliedToId, "replier"),
            new MentionUserCandidate(aliceId, "alice"),
            new MentionUserCandidate(bobId, "bob")
        };

        // Act
        var result = CommentMentionRecipientResolver.Resolve(
            ["author", "modeler", "replier", "alice", "bob"],
            candidates,
            AuthorId,
            ModelAuthorId,
            RepliedToId);

        // Assert
        result.Count.ShouldBe(2);
        result.ShouldContain(pair => pair.RecipientId == aliceId);
        result.ShouldContain(pair => pair.RecipientId == bobId);
    }
}