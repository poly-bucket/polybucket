using System;
using System.Collections.Generic;
using System.Linq;

namespace PolyBucket.Api.Features.Comments.Domain;

public readonly record struct MentionUserCandidate(Guid Id, string Username);

public static class CommentMentionRecipientResolver
{
    public static IReadOnlyList<(string Mention, Guid RecipientId)> Resolve(
        IReadOnlyList<string> mentionedNames,
        IReadOnlyList<MentionUserCandidate> candidates,
        Guid commentAuthorId,
        Guid? modelAuthorId,
        Guid? repliedToAuthorId)
    {
        if (mentionedNames.Count == 0)
        {
            return [];
        }

        var alreadyNotified = new HashSet<Guid> { commentAuthorId };
        if (modelAuthorId.HasValue)
        {
            alreadyNotified.Add(modelAuthorId.Value);
        }

        if (repliedToAuthorId.HasValue)
        {
            alreadyNotified.Add(repliedToAuthorId.Value);
        }

        var byMentionKey = new Dictionary<string, List<MentionUserCandidate>>(StringComparer.OrdinalIgnoreCase);
        foreach (var candidate in candidates)
        {
            if (!byMentionKey.TryGetValue(candidate.Username, out var list))
            {
                list = [];
                byMentionKey[candidate.Username] = list;
            }

            list.Add(candidate);
        }

        var results = new List<(string Mention, Guid RecipientId)>();
        foreach (var mention in mentionedNames)
        {
            if (!byMentionKey.TryGetValue(mention, out var matches) || matches.Count != 1)
            {
                continue;
            }

            var recipientId = matches[0].Id;
            if (alreadyNotified.Contains(recipientId))
            {
                continue;
            }

            alreadyNotified.Add(recipientId);
            results.Add((mention, recipientId));
        }

        return results;
    }
}