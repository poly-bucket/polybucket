using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;

using PolyBucket.Api.Features.Comments.CreateComment.Repository;
using PolyBucket.Api.Features.Comments.Domain;
using PolyBucket.Api.Features.Comments.GetCommentsForTarget.Domain;
using PolyBucket.Api.Features.Comments.Plugins;
using PolyBucket.Database.Entities.Comments;

namespace PolyBucket.Api.Features.Comments.CreateComment.Domain;

public interface ICreateCommentService
{
    Task<CreateCommentResult> CreateAsync(Guid userId, CommentTarget target, string content, Guid? parentCommentId, CancellationToken cancellationToken = default);
}

public sealed record CreateCommentResult(CommentResponse? Comment, string? ErrorMessage, bool NotFound = false);

public class CreateCommentService(
    ICreateCommentRepository repository,
    ICommentResponseMapper mapper,
    ICommentPermissionEvaluator permissions,
    ICommentTargetAccessEvaluator targetAccess) : ICreateCommentService
{
    public async Task<CreateCommentResult> CreateAsync(Guid userId, CommentTarget target, string content, Guid? parentCommentId, CancellationToken cancellationToken = default)
    {
        if (target.TargetType == CommentTargetType.Report)
        {
            return new CreateCommentResult(null, $"Comment target type {target.TargetType} is not supported");
        }

        if (!await targetAccess.CanAccessTargetAsync(target, userId, cancellationToken))
        {
            return new CreateCommentResult(null, null, NotFound: true);
        }

        try
        {
            var comment = await repository.AddCommentAsync(target, userId, content, parentCommentId, cancellationToken);
            var canEditAny = await permissions.CanEditAnyCommentAsync(userId, cancellationToken);
            var canDeleteAny = await permissions.CanDeleteAnyCommentAsync(userId, cancellationToken);
            var mapped = await mapper.MapAsync(new[] { comment }, userId, canDeleteAny, canEditAny, includeReplies: false, cancellationToken);
            return new CreateCommentResult(mapped[0], null);
        }
        catch (InvalidOperationException ex)
        {
            return new CreateCommentResult(null, ex.Message);
        }
    }
}